"""Optional persistent Windows supervisor for an existing, authorized game queue runner.

The game runner retains all publication, lease, exact-edit repair and check ownership.
This supervisor never edits a candidate, releases a lease or manufactures queue results.
"""
import argparse
import base64
import contextlib
import datetime as dt
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import time

PACKAGE = "com.geurts.gameforge.gitflow"
TRANSIENT = re.compile(r"timed out|timeout|could not resolve host|connection (?:reset|refused)|temporarily unavailable|network is unreachable", re.I)
AUTH = re.compile(r"authentication|authorization|not logged in|terminal prompts disabled|model.*not supported|model_not_found|credential", re.I)


def now():
    """Return a UTC heartbeat independent of the monotonic backoff clock."""
    return dt.datetime.now(dt.timezone.utc).isoformat()


def atomic(path, value):
    """Replace one owned machine-state file without partial JSON or secret arguments."""
    path = Path(path); path.parent.mkdir(parents=True, exist_ok=True)
    temporary = path.with_name(path.name + "." + str(os.getpid()) + ".tmp")
    temporary.write_text(json.dumps(value, indent=2, ensure_ascii=True) + "\n", encoding="utf-8")
    os.replace(temporary, path)


def safe_path(path):
    """Reject linked/reparse paths and overlong machine-owned state destinations."""
    path = Path(os.path.abspath(path))
    if len(str(path)) > 259: raise ValueError("Path exceeds 259 characters: " + str(path))
    for candidate in [path, *path.parents]:
        if candidate.is_symlink() or (hasattr(candidate, 'is_junction') and candidate.is_junction()):
            raise ValueError("Linked path is unsupported: " + str(candidate))
    return path


def run(command, cwd, timeout=60):
    """Run a bounded hidden child using existing account authorization, never interactive sign-in."""
    options = {"creationflags": subprocess.CREATE_NO_WINDOW} if os.name == "nt" else {}
    return subprocess.run(command, cwd=cwd, stdin=subprocess.DEVNULL, capture_output=True,
                          encoding="utf-8", errors="replace", timeout=timeout,
                          env=dict(os.environ, PYTHONUTF8="1", GIT_TERMINAL_PROMPT="0", GCM_INTERACTIVE="Never"), **options)


def git(repo, *arguments):
    """Read existing source identity without replacing refs, branches, index or worktree."""
    result = run(["git", "-C", str(repo), *arguments], repo)
    if result.returncode: raise ValueError("Git source inspection failed: " + redact(result.stderr[-1500:]))
    return result.stdout.strip()


def redact(value):
    """Keep common credential/token forms out of retained operational status."""
    value = re.sub(r"(https?://)[^/\s@]+@", r"\1[redacted]@", str(value))
    value = re.sub(r"(?i)(bearer\s+|(?:token|password|api[_-]?key)[=:]\s*)[^\s\"']+", r"\1[redacted]", value)
    return value[-3000:]


def installed_gitflow(repo):
    """Require actual resolved GitFlow source; a declared dependency alone is not installation."""
    lock_path = repo / "Packages/packages-lock.json"
    if not lock_path.is_file(): return False
    value = json.loads(lock_path.read_text(encoding="utf-8-sig"))['dependencies'].get(PACKAGE)
    if not value or value.get('source') != 'git': return False
    for folder in (repo / "Library/PackageCache").glob(PACKAGE + '@*'):
        package = folder / 'package.json'
        if package.is_file() and json.loads(package.read_text(encoding='utf-8-sig')).get('name') == PACKAGE:
            # Unity's Git cache folder suffix must agree with its actual lock hash.
            selected = str(value.get('hash', ''))
            if selected and folder.name.rsplit('@', 1)[-1] == selected[:12]: return True
    return False


def process_alive(pid):
    """Check OS liveness without trusting recorded PID metadata; unknown is not ownership proof."""
    if type(pid) is not int or pid <= 0: return False
    if os.name == 'nt':
        import ctypes
        from ctypes import wintypes
        kernel = ctypes.WinDLL('kernel32', use_last_error=True)
        kernel.OpenProcess.argtypes = [wintypes.DWORD, wintypes.BOOL, wintypes.DWORD]; kernel.OpenProcess.restype = wintypes.HANDLE
        kernel.GetExitCodeProcess.argtypes = [wintypes.HANDLE, ctypes.POINTER(wintypes.DWORD)]; kernel.GetExitCodeProcess.restype = wintypes.BOOL
        kernel.CloseHandle.argtypes = [wintypes.HANDLE]
        handle = kernel.OpenProcess(0x1000, False, pid)
        if not handle: return None if ctypes.get_last_error() == 5 else False
        try:
            code = wintypes.DWORD()
            return code.value == 259 if kernel.GetExitCodeProcess(handle, ctypes.byref(code)) else None
        finally: kernel.CloseHandle(handle)
    try: os.kill(pid, 0); return True
    except ProcessLookupError: return False
    except PermissionError: return None


def process_matches_runner(pid, config):
    """Verify the recorded live process actually runs this configured publisher; never print command lines."""
    alive = process_alive(pid)
    if alive is not True: return alive
    if os.name != 'nt': return None
    def quote(value): return "'" + str(value).replace("'", "''") + "'"
    script = "$queueProcess=Get-CimInstance Win32_Process -Filter 'ProcessId = " + str(pid) + "' -ErrorAction Stop; [pscustomobject]@{matches=($null -ne $queueProcess -and $queueProcess.CommandLine.IndexOf(" + quote(config['runner']) + ", [StringComparison]::OrdinalIgnoreCase) -ge 0 -and $queueProcess.CommandLine.IndexOf(" + quote(config['repo']) + ", [StringComparison]::OrdinalIgnoreCase) -ge 0 -and $queueProcess.CommandLine.Contains('processor-serve'))}|ConvertTo-Json -Compress"
    encoded = base64.b64encode(script.encode('utf-16-le')).decode('ascii')
    result = run(['powershell.exe', '-NoProfile', '-NonInteractive', '-EncodedCommand', encoded], config['repo'], timeout=15)
    if result.returncode: return None
    return json.loads(result.stdout).get('matches') is True


def runner_hashes(folder):
    """Pin the actual approved Python runner cohort; source updates need deliberate adoption."""
    return {path.name: hashlib.sha256(path.read_bytes()).hexdigest() for path in sorted(folder.glob('*.py'))}


def configure(args):
    """Adopt an existing configured game runner and write only machine-local Archangels configuration."""
    repo = safe_path(args.repo)
    if not installed_gitflow(repo): raise ValueError("GitFlow is not actually installed/resolved; core Archangels needs no GitFlow. No installation was attempted.")
    common = Path(git(repo, 'rev-parse', '--path-format=absolute', '--git-common-dir'))
    processor = common / 'integration_processor'
    current = json.loads((processor / 'config.json').read_text(encoding='utf-8-sig'))
    runner = safe_path(current['runner'])
    source_root = runner.parent.parent.parent
    if runner.name != 'integration_queue.py' or runner.parent.name != 'IntegrationQueue' or runner.parent.parent.name != 'Tools':
        raise ValueError("Only the inspected existing per-game IntegrationQueue runner is supported.")
    if Path(git(source_root, 'rev-parse', '--path-format=absolute', '--git-common-dir')).resolve() != common.resolve():
        raise ValueError('Configured runner source belongs to another repository; preserved.')
    if git(source_root, 'status', '--porcelain=v1', '--', 'Tools/IntegrationQueue'):
        raise ValueError("Runner source contains uncommitted work; review/commit its owning source before adoption.")
    if len(str(safe_path(current['integration_root']))) >= 40:
        raise ValueError("The existing runner's configured integration root must remain below 40 characters.")
    config = {'formatVersion': 1, 'enabled': True, 'machine': os.environ.get('COMPUTERNAME', ''),
              'repo': str(repo), 'python': str(Path(sys.executable).resolve()), 'runner': str(runner),
              'runnerHashes': runner_hashes(runner.parent), 'runnerCommit': git(source_root, 'rev-parse', 'HEAD'), 'runnerSourceRoot': str(source_root),
              'processorDirectory': str(processor), 'intervalSeconds': 30,
              'maximumTransientResumes': 3, 'configuredUtc': now(),
              'authorization': 'Explicit user-invoked setup; continuous assistance only through this configured game runner, preserving checks and task ownership.',
              'startupAuthentication': 's4u_network_unverified'}
    destination = safe_path(args.config)
    if destination.exists():
        existing = json.loads(destination.read_text(encoding='utf-8-sig'))
        if existing.get('repo') != str(repo): raise ValueError('Existing configuration belongs to another game; preserved.')
        config = dict(existing, **config)
        for key in ('intervalSeconds', 'maximumTransientResumes', 'startupAuthentication'):
            if key in existing: config[key] = existing[key]
    atomic(destination, config)
    return {'status': 'configured', 'config': str(destination), 'repo': str(repo), 'source': config['runnerCommit']}


def classify(status):
    """Permit only a bounded retry of concrete transient transport failures; retained/design/check failures need real progress."""
    blocker = status.get('blocker', '')
    if AUTH.search(blocker): return 'needs_credentials_or_model', False
    if status.get('status') == 'blocked':
        return ('transient_transport', True) if TRANSIENT.search(blocker) else ('needs_repair_or_decision', False)
    if status.get('status') in {'stopped', 'unconfigured'}: return 'stopped_by_operator', False
    return 'stale_or_crashed_processor', True


def preflight(config_path):
    """Probe actual noninteractive task credentials without printing tokens, editing source or invoking a model."""
    path = safe_path(config_path); config = json.loads(path.read_text(encoding='utf-8-sig')); repo = Path(config['repo'])
    if not installed_gitflow(repo): raise ValueError('GitFlow is unavailable; task-context queue probes stopped.')
    identity = run(['whoami'], repo)
    transport = run(['git', 'ls-remote', '--heads', 'origin', 'main'], repo, timeout=90)
    processor = json.loads((Path(config['processorDirectory'])/'config.json').read_text(encoding='utf-8-sig'))
    executable = shutil.which(processor.get('codex', 'codex'))
    login = run([executable, 'login', 'status'], repo) if executable else None
    value = {'observedUtc': now(), 'pid': os.getpid(), 'account': identity.stdout.strip(),
             'gitRemoteRead': 'passed' if transport.returncode == 0 and re.search(r'^[0-9a-f]{40}\s', transport.stdout) else 'failed',
             'gitError': None if transport.returncode == 0 else redact(transport.stderr[-1500:]),
             'codexExecutableAvailable': bool(executable), 'codexLocalLoginStatus': 'available' if login and login.returncode == 0 else 'unavailable',
             'codexInference': 'not_tested; local login status is not proof of model inference or account-default availability',
             'beforeSignInExecution': 'unverified_without_actual_boot', 'credentialsCopied': False}
    atomic(path.parent/'task-context-preflight.json', value)
    return value


@contextlib.contextmanager
def exclusive(path):
    """Serialize supervisors across sessions; the game runner separately owns its publisher locks/leases."""
    import msvcrt
    with Path(path).open('a+b') as stream:
        stream.seek(0); stream.write(b'0'); stream.flush(); stream.seek(0)
        try: msvcrt.locking(stream.fileno(), msvcrt.LK_NBLCK, 1)
        except OSError as error: raise ValueError('An Archangels supervisor already owns this configuration.') from error
        try: yield
        finally:
            stream.seek(0); msvcrt.locking(stream.fileno(), msvcrt.LK_UNLCK, 1)


class Supervisor:
    """Observe continuously and reuse the real game's bounded repair processor, without a second publisher or idle AI calls."""
    def __init__(self, config_path):
        self.config_path = safe_path(config_path)
        self.directory = self.config_path.parent
        self.memory_path = self.directory / 'retry-state.json'
        self.memory = json.loads(self.memory_path.read_text()) if self.memory_path.exists() else {'key': None, 'attempts': 0, 'nextEpoch': 0}
        self.last_event = None

    def runner(self, config, *arguments):
        """Call only an existing supported runner operation with UTF-8 and bounded hidden execution."""
        result = run([config['python'], '-X', 'utf8', config['runner'], '--repo', config['repo'], *arguments], config['repo'])
        if result.returncode: raise ValueError('Runner operation failed: ' + redact(result.stderr or result.stdout))
        return json.loads(result.stdout)

    def host_capability(self, config):
        """Advertise this independent host's narrow local control protocol; no queue operation starts."""
        try: available = installed_gitflow(safe_path(config['repo']))
        except (OSError, ValueError, KeyError): available = False
        atomic(self.directory / 'host-capabilities.json', dict(formatVersion=1, protocol='existing-runner-host-v1',
            repository=config['repo'], runner=config['runner'], runnerHashes=config['runnerHashes'],
            enabled=bool(config.get('enabled')) and available, watcherPid=os.getpid(), heartbeatUtc=now(),
            actions=['start', 'resume', 'request-stop']))

    def control_request(self, config):
        """Consume at most one explicit fingerprint-bound local request; uncertain outcomes never replay automatically."""
        requests = safe_path(self.directory / 'control-requests')
        if not requests.exists(): return
        for path in sorted(requests.glob('*.json')):
            safe_path(path)
            identifier = path.stem
            if not re.fullmatch('[0-9a-f]{32}', identifier): continue
            receipt = safe_path(self.directory / 'control-receipts' / (identifier + '.json'))
            if receipt.exists(): continue
            claim = safe_path(self.directory / 'control-inflight' / (identifier + '.json'))
            result = dict(formatVersion=1, requestId=identifier, completedUtc=now())
            try:
                value = json.loads(path.read_text(encoding='utf-8-sig'))
                required = {'formatVersion', 'requestId', 'createdUtc', 'action', 'repository', 'runner', 'runnerHashes', 'configurationSha256'}
                if set(value) != required or value['formatVersion'] != 1 or value['requestId'] != identifier: raise ValueError('Unsupported control request shape')
                created = dt.datetime.fromisoformat(value['createdUtc'])
                if created.tzinfo is None or not -10 <= (dt.datetime.now(dt.timezone.utc) - created).total_seconds() <= 300: raise ValueError('Control request expired or clock differs; review before a new explicit request')
                if value['repository'] != config['repo'] or value['runner'] != config['runner'] or value['runnerHashes'] != config['runnerHashes']: raise ValueError('Reviewed runner scope changed')
                legacy_config = safe_path(Path(config['processorDirectory']) / 'config.json')
                if hashlib.sha256(legacy_config.read_bytes()).hexdigest() != value['configurationSha256']: raise ValueError('Existing owner configuration changed')
                if claim.exists(): raise ValueError('Previous dispatch outcome is uncertain; inspect actual owner before issuing a new request')
                commands = {'start': ['processor-start'], 'resume': ['processor-start', '--resume', '--operator'], 'request-stop': ['processor-stop']}
                if value['action'] not in commands: raise ValueError('Unsupported host action')
                # Durable claim precedes dispatch, preventing accidental replay after a host crash.
                atomic(claim, dict(requestId=identifier, action=value['action'], claimedUtc=now()))
                outcome = self.runner(config, *commands[value['action']])
                result.update(status='dispatched', action=value['action'], reportedState=outcome.get('status', 'unknown'))
            except (OSError, ValueError, KeyError, subprocess.TimeoutExpired) as error:
                result.update(status='needs_reconciliation' if claim.exists() else 'rejected', detail=redact(str(error)))
            atomic(receipt, result)
            return

    def tick(self, config):
        """Inspect one fresh owner state and make at most one supported eligible restart/resume."""
        repo = safe_path(config['repo'])
        if not installed_gitflow(repo): return {'status': 'unavailable', 'detail': 'GitFlow was removed/unresolved; queue actions stopped. No automatic installation.'}
        if runner_hashes(Path(config['runner']).parent) != config['runnerHashes']:
            return {'status': 'needs_runner_review', 'detail': 'Runner source changed. Existing processor was not replaced; explicitly review/adopt the new committed runner.'}
        self.control_request(config)
        status = self.runner(config, 'processor-status')
        if status.get('running'):
            alive = process_matches_runner(status.get('pid'), config)
            if status.get('status') != 'running' or alive is not True:
                return {'status': 'owner_busy', 'recordedProcessorPid': status.get('pid'), 'recordedOwnerState': status.get('status'),
                        'recordedPidAlive': alive, 'detail': 'An exclusive queue owner or operator holds the real lock. Recorded publisher PID/state is not current publisher proof. No second processor was started.'}
            return {'status': 'processor_running', 'processorPid': status.get('pid'), 'phase': status.get('phase'), 'activeId': status.get('active_id'),
                    'detail': 'Real existing processor owns queue/checks/lease and invokes its bounded repair path when needed. This state alone does not prove a model is currently running.'}
        reason, eligible = classify(status)
        key = hashlib.sha256(json.dumps([status.get('status'), status.get('blocker'), config['runnerHashes']], sort_keys=True).encode()).hexdigest()
        if key != self.memory.get('key'):
            self.memory = {'key': key, 'attempts': 0, 'nextEpoch': 0}; atomic(self.memory_path, self.memory)
        if not eligible:
            return {'status': reason, 'detail': redact(status.get('blocker') or status.get('next') or reason), 'processorRunning': False,
                    'next': 'Preserve candidate/evidence and repair the actual blocker. Required checks, model/account support and ambiguous decisions remain enforced; no unchanged restart loop.'}
        if self.memory['attempts'] >= config['maximumTransientResumes']:
            return {'status': 'needs_operator', 'detail': 'Bounded restart budget exhausted for unchanged failure; original evidence retained.'}
        if time.time() < self.memory['nextEpoch']:
            return {'status': 'backoff', 'detail': reason, 'nextAttemptEpoch': self.memory['nextEpoch']}
        self.memory['attempts'] += 1
        self.memory['nextEpoch'] = time.time() + min(900, 60 * 2 ** (self.memory['attempts'] - 1)); atomic(self.memory_path, self.memory)
        command = ['processor-start']
        if status.get('status') == 'blocked': command += ['--resume', '--operator']
        result = self.runner(config, *command)
        return {'status': 'restart_requested', 'reason': reason, 'attempt': self.memory['attempts'], 'result': result,
                'detail': 'Supported idempotent start/resume requested; actual owner must be independently observed next tick.'}

    def publish(self, state):
        """Write a fresh heartbeat and append only meaningful state changes, with no notification spam or credentials."""
        signature = json.dumps(state, sort_keys=True)
        value = dict(state, watcherPid=os.getpid(), heartbeatUtc=now(), machine=os.environ.get('COMPUTERNAME', ''))
        atomic(self.directory / 'status.json', value)
        if signature != self.last_event:
            with (self.directory / 'events.jsonl').open('a', encoding='utf-8') as stream: stream.write(json.dumps(value, ensure_ascii=True) + '\n')
            self.last_event = signature

    def serve(self):
        """Run until explicitly disabled, preserving existing shared queue activity on watcher shutdown."""
        with exclusive(self.directory / 'watcher.lock'):
            while True:
                config = json.loads(self.config_path.read_text(encoding='utf-8-sig'))
                if config.get('formatVersion') != 1: raise ValueError('Unsupported worker configuration version; original configuration retained.')
                if config.get('machine') != os.environ.get('COMPUTERNAME', ''): raise ValueError('This machine configuration belongs to another computer.')
                self.host_capability(config)
                if not config.get('enabled'):
                    self.publish({'status': 'disabled', 'detail': 'Watcher disabled; existing shared processor was not force-terminated.'}); return
                try: self.publish(self.tick(config))
                except (OSError, ValueError, KeyError, subprocess.TimeoutExpired) as error:
                    self.publish({'status': 'inspection_failed', 'detail': redact(type(error).__name__ + ': ' + str(error))})
                time.sleep(max(15, min(300, int(config['intervalSeconds']))))


def main():
    """Expose explicit setup/start/stop/status controls without automatically installing packages or starting on import."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--config', required=True)
    sub = parser.add_subparsers(dest='action', required=True)
    setup = sub.add_parser('configure'); setup.add_argument('--repo', required=True)
    sub.add_parser('serve'); sub.add_parser('disable'); sub.add_parser('enable'); sub.add_parser('status'); sub.add_parser('preflight')
    args = parser.parse_args()
    if args.action == 'configure': result = configure(args)
    elif args.action in {'disable', 'enable'}:
        path = safe_path(args.config); value = json.loads(path.read_text()); value['enabled'] = args.action == 'enable'; atomic(path, value)
        result = {'status': args.action + 'd', 'config': str(path)}
    elif args.action == 'serve': Supervisor(args.config).serve(); return
    elif args.action == 'preflight': result = preflight(args.config)
    else:
        path = safe_path(args.config).parent / 'status.json'; result = json.loads(path.read_text()) if path.exists() else {'status': 'not_started'}
    print(json.dumps(result, indent=2, ensure_ascii=True))


if __name__ == '__main__':
    try: main()
    except (OSError, ValueError, KeyError) as error:
        print(json.dumps({'status': 'failed', 'detail': redact(type(error).__name__ + ': ' + str(error))})); raise SystemExit(1)
