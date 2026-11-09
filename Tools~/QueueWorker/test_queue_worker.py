"""Small acceptance set for safe restart eligibility, optional gating and no duplicate publisher calls."""
import importlib.util
import json
import os
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

spec = importlib.util.spec_from_file_location('queue_worker', Path(__file__).with_name('queue_worker.py'))
worker = importlib.util.module_from_spec(spec); spec.loader.exec_module(worker)


class WorkerAcceptance(unittest.TestCase):
    """Verify actual safety/operational boundaries without contacting a live queue or model."""
    def test_classification_preserves_real_blockers(self):
        """Unknown retained work, model auth and explicit stop never become transport retries."""
        for blocker in ['retained candidate work', 'required runtime check failed', 'ambiguous merge decision']:
            self.assertEqual(worker.classify({'status':'blocked','blocker':blocker}), ('needs_repair_or_decision',False))
        self.assertEqual(worker.classify({'status':'blocked','blocker':'Authentication failed'}),('needs_credentials_or_model',False))
        self.assertEqual(worker.classify({'status':'blocked','blocker':'Git timed out'}),('transient_transport',True))
        self.assertEqual(worker.classify({'status':'stopped'}),('stopped_by_operator',False))

    def test_running_owner_is_never_started_again(self):
        """A live existing owner is observed once and never replaced by another publisher."""
        with tempfile.TemporaryDirectory() as directory:
            root=Path(directory); config={'repo':str(root),'runner':str(root/'integration_queue.py'),'runnerHashes':{},'python':'python'}
            supervisor=worker.Supervisor(root/'config.json')
            with patch.object(worker,'installed_gitflow',return_value=True), patch.object(worker,'runner_hashes',return_value={}), patch.object(worker,'process_matches_runner',return_value=True), patch.object(supervisor,'runner',return_value={'running':True,'status':'running','pid':123,'phase':'Validating','active_id':'q_test'}) as operation:
                result=supervisor.tick(config)
            self.assertEqual(result['status'],'processor_running'); operation.assert_called_once_with(config,'processor-status')

    def test_operator_lock_with_stale_pid_is_not_reported_as_live_publisher(self):
        """A real held lock can belong to maintenance while old processor metadata remains."""
        with tempfile.TemporaryDirectory() as directory:
            root=Path(directory);config={'repo':directory,'runner':str(root/'integration_queue.py'),'runnerHashes':{},'python':'python'};supervisor=worker.Supervisor(root/'config.json')
            with patch.object(worker,'installed_gitflow',return_value=True), patch.object(worker,'runner_hashes',return_value={}), patch.object(worker,'process_matches_runner',return_value=False), patch.object(supervisor,'runner',return_value={'running':True,'status':'blocked','pid':123}) as operation:
                result=supervisor.tick(config)
            self.assertEqual(result['status'],'owner_busy');self.assertNotIn('processorPid',result);self.assertEqual(result['recordedProcessorPid'],123)
            operation.assert_called_once_with(config,'processor-status')

    def test_absent_gitflow_starts_nothing(self):
        """Optional package removal stops queue actions while preserving core source and runner state."""
        with tempfile.TemporaryDirectory() as directory:
            supervisor=worker.Supervisor(Path(directory)/'config.json')
            with patch.object(worker,'installed_gitflow',return_value=False), patch.object(supervisor,'runner') as operation:
                result=supervisor.tick({'repo':directory})
            self.assertEqual(result['status'],'unavailable'); operation.assert_not_called()

    def test_transport_resumes_are_bounded_and_persisted(self):
        """One supported resume is followed by backoff and retained budget, without editing queue data."""
        with tempfile.TemporaryDirectory() as directory:
            root=Path(directory); config={'repo':directory,'runner':str(root/'integration_queue.py'),'runnerHashes':{},'python':'python','maximumTransientResumes':3}
            supervisor=worker.Supervisor(root/'config.json')
            state={'running':False,'status':'blocked','blocker':'Connection reset'}
            with patch.object(worker,'installed_gitflow',return_value=True), patch.object(worker,'runner_hashes',return_value={}), patch.object(supervisor,'runner',side_effect=[state,{'status':'starting','pid':7},state]) as operation:
                self.assertEqual(supervisor.tick(config)['status'],'restart_requested')
                self.assertEqual(supervisor.tick(config)['status'],'backoff')
            self.assertEqual(operation.call_args_list[1].args[1:],('processor-start','--resume','--operator'))
            self.assertEqual(worker.Supervisor(root/'config.json').memory['attempts'],1)

    def test_resolved_package_required_not_only_manifest(self):
        """GitFlow declaration alone does not enable boot queue work."""
        with tempfile.TemporaryDirectory() as directory:
            root=Path(directory); (root/'Packages').mkdir(); lock=root/'Packages/packages-lock.json'
            lock.write_text(json.dumps({'dependencies':{worker.PACKAGE:{'source':'git','hash':'a'*40}}}))
            self.assertFalse(worker.installed_gitflow(root))
            package=root/'Library/PackageCache'/ (worker.PACKAGE+'@'+'a'*12); package.mkdir(parents=True)
            (package/'package.json').write_text(json.dumps({'name':worker.PACKAGE,'version':'0.1.2'}))
            self.assertTrue(worker.installed_gitflow(root))

    def test_host_control_dispatch_is_once_and_scope_bound(self):
        """Only a fixed explicitly scoped operation dispatches once; changed config stays untouched."""
        with tempfile.TemporaryDirectory() as directory:
            root=Path(directory);control=root/'processor';control.mkdir();legacy=control/'config.json';legacy.write_text('{}')
            config={'repo':directory,'runner':str(root/'integration_queue.py'),'runnerHashes':{},'processorDirectory':str(control)}
            request=dict(formatVersion=1,requestId='a'*32,createdUtc=worker.now(),action='resume',repository=directory,runner=config['runner'],runnerHashes={},configurationSha256=worker.hashlib.sha256(legacy.read_bytes()).hexdigest())
            worker.atomic(root/'control-requests'/('a'*32+'.json'),request);supervisor=worker.Supervisor(root/'config.json')
            with patch.object(supervisor,'runner',return_value={'status':'starting'}) as operation:
                supervisor.control_request(config);supervisor.control_request(config)
                operation.assert_called_once_with(config,'processor-start','--resume','--operator')
                request['requestId']='b'*32;request['configurationSha256']='0'*64;worker.atomic(root/'control-requests'/('b'*32+'.json'),request);supervisor.control_request(config)
                self.assertEqual(operation.call_count,1)
            self.assertEqual(json.loads((root/'control-receipts'/('a'*32+'.json')).read_text())['status'],'dispatched')
            self.assertEqual(json.loads((root/'control-receipts'/('b'*32+'.json')).read_text())['status'],'rejected')

    def test_host_control_uncertain_claim_is_not_replayed(self):
        """An interrupted dispatch retains a reconciliation receipt and never retries implicitly."""
        with tempfile.TemporaryDirectory() as directory:
            root=Path(directory);control=root/'processor';control.mkdir();legacy=control/'config.json';legacy.write_text('{}')
            config={'repo':directory,'runner':str(root/'integration_queue.py'),'runnerHashes':{},'processorDirectory':str(control)}
            identifier='c'*32;request=dict(formatVersion=1,requestId=identifier,createdUtc=worker.now(),action='resume',repository=directory,runner=config['runner'],runnerHashes={},configurationSha256=worker.hashlib.sha256(legacy.read_bytes()).hexdigest())
            worker.atomic(root/'control-requests'/(identifier+'.json'),request);worker.atomic(root/'control-inflight'/(identifier+'.json'),{'previous':'uncertain'})
            with patch.object(worker.Supervisor,'runner') as operation:worker.Supervisor(root/'config.json').control_request(config);operation.assert_not_called()
            self.assertEqual(json.loads((root/'control-receipts'/(identifier+'.json')).read_text())['status'],'needs_reconciliation')

    def test_status_redacts_common_secret_shapes(self):
        """Operational notifications do not retain embedded credential forms."""
        value=worker.redact('https://user:secret@example.com token=abc password=xyz Bearer 123')
        for secret in ['user:secret','abc','xyz','Bearer 123']: self.assertNotIn(secret,value)


if __name__ == '__main__': unittest.main(verbosity=2)
