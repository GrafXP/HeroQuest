"""Drives SoundCraft without a window: one engine per Session, commands in, results out."""
import json
import os
import subprocess
from pathlib import Path

CLI = Path(os.environ.get('SOUNDCRAFT_CLI', r'C:\Program Files\ArtCraft\SoundCraft\soundcraft-cli.exe'))


class Session:
    def __init__(self):
        self._engine = subprocess.Popen([str(CLI), 'mcp'], stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL, text=True, encoding='utf-8')
        self._id = 0
        self._call('initialize', protocolVersion='2025-06-18', capabilities={}, clientInfo={'name': 'score', 'version': '1'})
        self._send({'jsonrpc': '2.0', 'method': 'notifications/initialized'})

    def _send(self, message):
        self._engine.stdin.write(json.dumps(message) + '\n')
        self._engine.stdin.flush()

    def _call(self, method, **params):
        self._id += 1
        self._send({'jsonrpc': '2.0', 'id': self._id, 'method': method, 'params': params})
        while line := self._engine.stdout.readline():
            reply = json.loads(line)
            if reply.get('id') == self._id:
                if 'error' in reply: raise RuntimeError(f'{method} {params}: {reply["error"]}')
                return reply['result']
        raise RuntimeError('SoundCraft closed the connection')

    def _tool(self, name, **arguments):
        result = self._call('tools/call', name=name, arguments=arguments)
        text = '\n'.join(part.get('text', '') for part in result['content'])
        if result.get('isError'): raise RuntimeError(f'{name} {str(arguments)[:300]}: {text}')
        return json.loads(text) if text[:1] in '{[' else text

    def run(self, command, **params):
        return self._tool('execute', command=command, params=params)

    def batch(self, calls):
        """Many (command, params) pairs."""
        for i in range(0, len(calls), 1000):
            self._tool('batch', calls=[{'command': c, 'params': p} for c, p in calls[i:i + 1000]])

    def close(self):
        self._engine.stdin.close()
        self._engine.wait(20)

    def __enter__(self): return self
    def __exit__(self, *_): self.close()
