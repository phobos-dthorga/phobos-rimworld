"""Every setting registered for the setup wizard is asked by a question, or listed with a reason (Framework 0.575.0).

The wizard asks only what its PhobosSetupQuestionDefs name, so a setting registered with SetupSettings.Tick or Choice and named by no
question is a promise nobody keeps: "the wizard offers the switch" while it never does. This holds the two together
(docs/development/first-load-setup-wizard.md; failing the gate is the agent's default, for the owner to revise):

- every registered setting is set by some question, or listed in config/setup-coverage.json's settingsWindowOnly with its reason
  (which may also name a saved key never registered, kept to the settings window for the reason it gives);
- every setting a question names is registered, and every listed one is registered and asked by no question;
- no setting is set by two questions, which would each undo the other's answer;
- every question names a topic there is, and waits only on questions asked before it (slice wz-s1): one that waits on a later one
  would never be asked, which the game says only in its log.

Settings are read from the C#: the first argument of a Tick or Choice call (SetupSettings' own, and each mod's Tick helper around it).

Since 18 Dec 2026 (the owner: the wizard "doesn't seem to be kept updated nor relevant over time"), every saved key of every
ModSettings class is held too: it is registered (its key or field named in a Tick or Choice call), or listed in
config/setup-coverage.json under notASetting (state the mod keeps, never a player's choice) or notYetRegistered (the backlog found
that day, which may only shrink). So a new setting cannot pass the gate without the wizard hearing of it.
"""
import importlib.util
import json
import re
import unittest
from collections import defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
COVERAGE = ROOT / 'config' / 'setup-coverage.json'

REGISTERED = re.compile(r'\b(?:Tick|Choice)(?:<[^>()]*>)?\(\s*"([a-z]+\.[A-Za-z]+)"')
QUESTION = re.compile(r'<Phobos\.Framework\.Setup\.PhobosSetupQuestionDef>(.*?)</Phobos\.Framework\.Setup\.PhobosSetupQuestionDef>', re.S)
DEF_NAME = re.compile(r'<defName>\s*(\S+?)\s*</defName>')
SETTING = re.compile(r'<setting>\s*(\S+?)\s*</setting>')


def registered():
    """{setting id: the files that register it}."""
    found = defaultdict(set)
    for path in (ROOT / 'src').rglob('*.cs'):
        text = path.read_text(encoding='utf-8')
        if 'SetupSettings' not in text:
            continue
        for sid in REGISTERED.findall(text):
            found[sid].add(path.relative_to(ROOT).as_posix())
    return found


CALL = re.compile(r'\b(?:Tick|Choice)(?:<[^>()]*>)?\(\s*"[a-z]+\.[A-Za-z]+"(.{0,600}?)\)\s*;', re.S)


def saved_settings():
    """{saved key: its field} of every ModSettings class in src/, read by mod-settings.py's reader."""
    spec = importlib.util.spec_from_file_location('mod_settings', ROOT / 'scripts' / 'mod-settings.py')
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    keys = {}
    for entries in module.defaults_document()['classes'].values():
        for key, entry in entries.items():
            keys[key] = entry.get('field') or key
    return keys


def registration_bodies():
    """The text of every Tick or Choice call after its setting ID, where its get and set name the field."""
    bodies = []
    for path in (ROOT / 'src').rglob('*.cs'):
        text = path.read_text(encoding='utf-8')
        if 'Tick' in text or 'Choice' in text:
            bodies.extend(CALL.findall(text))
    return bodies


def unregistered(keys, bodies):
    """The saved keys no Tick or Choice call names, by key or by field."""
    joined = '\n'.join(bodies)
    return sorted(k for k, field in keys.items()
                  if not re.search(r'\b(%s|%s)\b' % (re.escape(k), re.escape(field)), joined))


def asked():
    """{setting id: the questions that set it}."""
    found = defaultdict(set)
    for path in (ROOT / 'mods').rglob('*.xml'):
        text = path.read_text(encoding='utf-8')
        for body in QUESTION.findall(text):
            name = DEF_NAME.search(body)
            for sid in SETTING.findall(body):
                found[sid].add(name.group(1) if name else path.name)
    return found


TOPIC = re.compile(r'<Phobos\.Framework\.Setup\.PhobosSetupTopicDef>(.*?)</Phobos\.Framework\.Setup\.PhobosSetupTopicDef>', re.S)


def _tag(body, name):
    found = re.search(rf'<{name}>\s*(\S+?)\s*</{name}>', body)
    return found.group(1) if found else None


def places():
    """({topic: its order}, {question: (its topic, its order, the questions it waits on)})."""
    topics, questions = {}, {}
    for path in (ROOT / 'mods').rglob('*.xml'):
        text = path.read_text(encoding='utf-8')
        for body in TOPIC.findall(text):
            topics[_tag(body, 'defName')] = float(_tag(body, 'order') or 100)
        for body in QUESTION.findall(text):
            questions[_tag(body, 'defName')] = (_tag(body, 'topic'), float(_tag(body, 'order') or 100),
                                                re.findall(r'<question>\s*(\S+?)\s*</question>', body))
    return topics, questions


class SetupCoverageTests(unittest.TestCase):
    def setUp(self):
        self.registered = registered()
        self.asked = asked()
        self.listed = json.loads(COVERAGE.read_text(encoding='utf-8'))['settingsWindowOnly']

    def test_reader_finds_the_settings(self):
        # A reader that finds nothing would pass every other test.
        self.assertGreater(len(self.registered), 50)
        self.assertGreater(len(self.asked), 50)

    def test_every_registered_setting_is_asked_or_listed(self):
        missing = sorted(s for s in self.registered if s not in self.asked and s not in self.listed)
        self.assertEqual([], missing, 'a setting is registered for the wizard but no question asks it: add a question, or list it '
                                      'in config/setup-coverage.json with the reason it stays in the settings window')

    def test_every_asked_setting_is_registered(self):
        unknown = sorted(f'{s} ({", ".join(sorted(q))})' for s, q in self.asked.items() if s not in self.registered)
        self.assertEqual([], unknown, 'a question names a setting no SetupSettings.Tick or Choice registers')

    def test_listed_settings_are_registered_and_unasked(self):
        saved = saved_settings()
        stale = sorted(s for s in self.listed if (s not in self.registered and s not in saved) or s in self.asked)
        self.assertEqual([], stale, 'config/setup-coverage.json lists a setting that is asked by a question, or neither registered nor saved')
        blank = sorted(s for s, why in self.listed.items() if not str(why).strip())
        self.assertEqual([], blank, 'every setting kept to the settings window says why')

    def test_no_setting_is_set_by_two_questions(self):
        twice = sorted(f'{s}: {", ".join(sorted(q))}' for s, q in self.asked.items() if len(q) > 1)
        self.assertEqual([], twice, 'two questions set one setting, so the later answer undoes the earlier')

    def test_every_question_has_a_topic_and_waits_on_earlier_ones(self):
        topics, questions = places()
        self.assertGreater(len(questions), 50)
        self.assertEqual([], sorted(f'{q}: {t}' for q, (t, _, _) in questions.items() if t not in topics), 'a question names a topic there is not')
        place = {q: (topics[t], order) for q, (t, order, _) in questions.items()}
        late = sorted(f'{q} waits on {w}' for q, (_, _, waits) in questions.items() for w in waits if w not in place or place[w] >= place[q])
        self.assertEqual([], late, 'a question waits on one that is not asked before it, so it would never be asked')

    def test_every_saved_setting_is_registered_or_listed(self):
        coverage = json.loads(COVERAGE.read_text(encoding='utf-8'))
        known = set(coverage.get('notASetting', {})) | set(coverage.get('notYetRegistered', {})) | set(coverage['settingsWindowOnly'])
        loose = unregistered(saved_settings(), registration_bodies())
        missing = [k for k in loose if k not in known]
        self.assertEqual([], missing, 'a saved setting the wizard never hears of: register it with SetupSettings.Tick or Choice '
                                      '(then ask it, or list it under settingsWindowOnly), or list it under notASetting with why')
        stale = sorted(k for k in coverage.get('notYetRegistered', {}) if k not in loose)
        self.assertEqual([], stale, 'notYetRegistered lists a key now registered or gone: take it off the backlog')


if __name__ == '__main__':
    unittest.main()
