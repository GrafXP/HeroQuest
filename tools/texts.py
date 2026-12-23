"""Collects every text the player can read and checks the translations in locale/.

    python tools/texts.py            check: exit code 1 if a language lacks a text or a part such as {0} of it
    python tools/texts.py --write    also write locale/texts.pot, and bring the xx.po files up to date: new texts are
                                     added empty, texts that are gone are dropped, translations are kept
    python tools/texts.py --suspects list sentences in the code that nobody would translate

How a text gets in (see "Languages" in the README):
  * inside Lang.T, Lang.N, Lang.K or Lang.Key;
  * handed to Whisper, Announce, Remark, Tell, Glance or a menu Card, which translate it themselves;
  * as Label, Prompt, Title, Subtitle, Epithet, Farewell, Text or Line of something that is shown;
  * in a table between the comments [texts] and [/texts];
  * as Text or text of a node in a scene.
"""
import pathlib, re, sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
LOCALE = ROOT / 'locale'
CALLS = {'T', 'N', 'K', 'Key', 'Whisper', 'Announce', 'Remark', 'Tell', 'Glance', 'Card'}
SAY = {'scripts/UI/SatchelMenu.cs', 'scripts/UI/MainMenu.cs'}      # elsewhere Say plays a sound
SHOWN = re.compile(r'\b(?:Label|Prompt|Title|Subtitle|Epithet|Farewell|Text|Line)\b\s*(?:=>|=(?!=))')
ID = re.compile(r'^[a-z0-9_./:#-]*$|^[A-Z0-9 ]$')                  # names inside the program, single keys
MEASURE = re.compile(r'^[\d.]+ m$')
QUIET = re.compile(r'GD\.|Print\(|Exception|DemoPilot|StringName|\$"(state|anim|speed|stamina|fps) ')
PART = re.compile(r'\{[a-z_0-9]+(?::[^}]*)?\}')


class Text(str):
    many = None


def tokens(code):
    """Strings, words and brackets of a C# file, without comments. Strings are (at, 'str', value, interpolated)."""
    i, n, out = 0, len(code), []
    simple = {'n': '\n', 't': '\t', '"': '"', '\\': '\\', "'": "'", '0': '\0', 'r': '\r'}
    while i < n:
        c = code[i]
        if code.startswith('//', i):
            end = code.find('\n', i)
            end = n if end < 0 else end
            mark = re.search(r'\[(/?)texts\]\s*$', code[i:end])
            if mark: out.append((i, 'end' if mark[1] else 'begin', '', False))
            i = end
        elif code.startswith('/*', i): i = code.index('*/', i) + 2
        elif c == "'":
            i += 4 if code[i + 1] == '\\' else 3
        elif c == '"' or c in '$@' and re.match(r'[$@]+"', code[i:i + 3]):
            start = i
            while code[i] != '"': i += 1
            dollar, i, value = '$' in code[start:i], i + 1, ''
            while code[i] != '"':
                if code[i] == '\\':
                    value += simple.get(code[i + 1], '?')
                    i += 2
                elif dollar and code[i] == '{' and code[i + 1] != '{':
                    depth, j = 0, i
                    while True:         # what stands in the braces is code again, with strings of its own
                        if code[j] == '"':
                            j += 1
                            while code[j] != '"': j += 2 if code[j] == '\\' else 1
                        depth += (code[j] == '{') - (code[j] == '}')
                        j += 1
                        if depth == 0: break
                    out += [(i + 1 + a, *rest) for a, *rest in tokens(code[i + 1:j - 1])]
                    value += '{}'
                    i = j
                else:
                    value += code[i]
                    i += 1
            i += 1
            out.append((start, 'str', value, dollar))
        elif c.isalpha() or c == '_':
            word = re.match(r'\w+', code[i:])[0]
            out.append((i, 'word', word, False))
            i += len(word)
        else:
            if not c.isspace(): out.append((i, c, '', False))
            i += 1
    return sorted(out, key=lambda t: t[0])


def collect_code(path, texts, problems, suspects):
    code, name = path.read_text('utf-8-sig'), path.relative_to(ROOT).as_posix()
    toks = tokens(code)
    line = lambda at: code.count('\n', 0, at) + 1
    taken = set()

    def take(k, explicit):
        at, _, value, dollar = toks[k]
        taken.add(at)
        if not explicit and (ID.match(value) or value.startswith('res://')) or not re.search(r'[^\W\d_]{2}', value.replace('{}', '')): return None
        if dollar:
            problems.append(f'{name}:{line(at)}: put together from parts, so it cannot be translated. Use Lang.T("... {{0}}", part): "{value}"')
            return None
        texts.setdefault(value, Text(value))
        texts[value].__dict__.setdefault('at', []).append(f'{name}:{line(at)}')
        return value

    def span(k, explicit, skip=0):
        """Takes the strings from the bracket or operator at k to its end, but not those of other calls inside."""
        depth, commas, found, calls = 0, 0, [], []
        for j in range(k, len(toks)):
            kind = toks[j][1]
            if kind in '([{' and len(kind) == 1:
                called = kind == '(' and toks[j - 1][1] == 'word' and j > k and toks[j - 1][2] not in ('return', 'switch', 'is', 'and', 'or', 'new')
                calls.append(called and toks[j - 1][2] not in CALLS)
                depth += 1
            elif kind in ')]}' and len(kind) == 1:
                depth -= 1
                if depth < 0: return found
                calls.pop()
                if depth == 0 and toks[k][1] == '(': return found
            elif kind == ',' and depth == (toks[k][1] == '('):
                if toks[k][1] != '(': return found
                commas += 1
            elif kind == ';' and depth == 0: return found
            elif kind == 'str' and not any(calls) and commas >= skip:
                if toks[j - 1][1] == '=' and toks[j - 2][1] in '=!' or toks[j - 1][2] == 'is': continue
                value = take(j, explicit)
                if value: found.append(value)
        return found

    inside = False
    for k, (at, kind, value, _) in enumerate(toks):
        if kind in ('begin', 'end'): inside = kind == 'begin'
        elif kind == 'str' and inside and at not in taken: take(k, False)
        elif kind == 'word' and k + 1 < len(toks):
            if toks[k + 1][1] == '(' and (value in CALLS or value == 'Say' and name in SAY) and toks[k - 1][2] not in ('string', 'void', 'MenuCard'):
                found = span(k + 1, value in ('T', 'N', 'K', 'Key'), 1 if value == 'Card' else 0)
                if value == 'N' and len(found) == 2: texts[found[0]].many = found[1]
            elif SHOWN.match(code, at) and toks[k - 1][2] not in ('const',):
                j = k + 1
                while toks[j][1] in '=>': j += 1
                span(j, False)
    for at, kind, value, _ in toks:
        source = code[code.rfind('\n', 0, at) + 1:code.find('\n', at)]
        if kind == 'str' and at not in taken and re.search(r'[^\W\d_]{2,} +[^\W\d_]{2,}|^[A-Z][a-z]+[.!?]$', value) and not QUIET.search(source) and value not in texts:
            suspects.append(f'{name}:{line(at)}: "{value}"')


def collect():
    texts, problems, suspects = {}, [], []
    for path in sorted((ROOT / 'scripts').rglob('*.cs')): collect_code(path, texts, problems, suspects)
    for path in sorted((ROOT / 'scenes').glob('*.tscn')):
        scene = path.read_text('utf-8')
        for m in re.finditer(r'^[Tt]ext = "((?:[^"\\]|\\.)*)"', scene, re.M | re.S):
            value = m[1].replace('\\n', '\n').replace('\\"', '"').replace('\\\\', '\\')
            if MEASURE.match(value): continue
            texts.setdefault(value, Text(value))
            texts[value].__dict__.setdefault('at', []).append(f'scenes/{path.name}:{scene.count(chr(10), 0, m.start()) + 1}')
    seconds = {t.many for t in texts.values() if t.many}
    return {k: v for k, v in texts.items() if k not in seconds}, problems, suspects


def quote(text):
    text = text.replace('\\', '\\\\').replace('"', '\\"')
    if '\n' not in text: return f'"{text}"'
    return '""\n' + '\n'.join(f'"{part}"' for part in text.replace('\n', '\\n\n').split('\n') if part)


def read_po(path):
    """{english: [translations]}, and the header."""
    entries, field, item = {}, None, {}
    unquote = lambda s: re.sub(r'\\(.)', lambda m: {'n': '\n', 't': '\t'}.get(m[1], m[1]), s[1:-1])

    def close():
        if 'msgid' in item: entries[item['msgid']] = [item[k] for k in sorted(item) if k.startswith('msgstr')]
        item.clear()

    for raw in path.read_text('utf-8').splitlines() + ['']:
        row = raw.strip()
        if m := re.match(r'(msgid_plural|msgid|msgstr(?:\[\d\])?)\s+(".*")$', row):
            if m[1] == 'msgid': close()
            field = m[1]
            item[field] = unquote(m[2])
        elif row.startswith('"') and field: item[field] += unquote(row)
    close()
    return entries, entries.pop('', [''])[0]


def write_po(path, texts, known, header):
    out = ['# Texts of HeroQuest. tools/texts.py --write keeps this file up to date.', 'msgid ""', f'msgstr {quote(header)}', '']
    for value, text in texts.items():
        said = known.get(value, [])
        out += [f'#: {" ".join(sorted(set(text.at))[:3])}', f'msgid {quote(value)}']
        if text.many:
            said = (said + ['', ''])[:max(2, len(said))]
            out += [f'msgid_plural {quote(text.many)}'] + [f'msgstr[{i}] {quote(s)}' for i, s in enumerate(said)]
        else: out.append(f'msgstr {quote(said[0] if said else "")}')
        out.append('')
    path.write_text('\n'.join(out), 'utf-8', newline='\n')


def main():
    texts, problems, suspects = collect()
    write = '--write' in sys.argv
    if '--suspects' in sys.argv: print('\n'.join(suspects) or 'nothing suspicious')
    if write:
        LOCALE.mkdir(exist_ok=True)
        write_po(LOCALE / 'texts.pot', texts, {}, 'Content-Type: text/plain; charset=UTF-8\nPlural-Forms: nplurals=2; plural=(n != 1);\n')
    for path in sorted(LOCALE.glob('*.po')):
        known, header = read_po(path)
        missing = [t for t in texts if not any(known.get(t, []))]
        for value, text in texts.items():
            for said in filter(None, known.get(value, [])):
                source = text.many or value
                if sorted(PART.findall(said)) != sorted(PART.findall(source)) and not (text.many and '{0}' not in said):
                    problems.append(f'{path.name}: other parts than in English: "{value}" -> "{said}"')
        gone = [t for t in known if t not in texts]
        print(f'{path.name}: {len(texts) - len(missing)} of {len(texts)} texts' + (f', {len(gone)} no longer used' if gone else ''))
        problems += [f'{path.name}: missing: "{t}"'.replace('\n', '\\n') for t in missing]
        if write: write_po(path, texts, known, header)
    print(f'{len(texts)} texts, {len(problems)} problems')
    print('\n'.join(problems))
    sys.exit(1 if problems else 0)


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    main()
