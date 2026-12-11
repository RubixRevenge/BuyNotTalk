'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');

const assembly = fs.readFileSync(process.argv[2], 'utf8');
const functions = new Map();
for (const [, name, body] of assembly.matchAll(/^\s*\.function (\S+)[^\r\n]*\r?\n([\s\S]*?)^\s*\.endFunction/gm)) {
    const code = body.match(/\.code\s*\r?\n([\s\S]*?)\.endCode/)?.[1];
    if (code === undefined) continue;
    const lines = code.trim().split(/\r?\n/).map(line => line.split(' ;@line')[0].trim());
    functions.set(name, lines.filter(Boolean));
}

const expanded = process.argv[5] === '--neon-expansion';
const hasLogging = functions.has('TraceDiagnostic');
const cityQuest = '::DialogueUCNewAtlantis_var';
const hopeQuest = '::DialogueHopeTown_var';
const neonQuest = '::DialogueFCNeon_var';
const locationProperties = new Map([
    ['::CityNewAtlantisLocation_var', 'New Atlantis'],
    ['::CityNeonLocation_var', 'Neon'],
    ['::HopeTownLocation_var', 'HopeTown'],
]);

// Execute the compiled control flow with explicit stand-ins for Starfield natives.
// Unknown instructions or native calls fail the test, including automatic service calls.
function runEvent(event, initial, choices, location, running, { fail = false, nested = false, missing = false, sender = hopeQuest, option = () => 0, missingOption = false, repeat = 1 } = {}) {
    const done = new Set(initial);
    const requests = [];
    const messages = [];
    const registrations = new Set();

    const guards = new Set();
    let inFlight = false;
    let reentered = false;

    function execute(name, message) {
        const lines = functions.get(name);
        assert(lines, name);
        const labels = new Map(lines.flatMap((line, i) => line.endsWith(':') ? [[line.slice(0, -1), i]] : []));
        const vars = new Map([
            [cityQuest, cityQuest], [neonQuest, neonQuest], [hopeQuest, missing ? null : hopeQuest],
            ['::DiagnosticLogging_var', missingOption ? null : 'loggingOption'], ['asMessage', message],
            ...locationProperties, ['akSender', sender], ['None', null], ['True', true], ['False', false],
        ]);
        const read = key => {
            if (/^-?\d+(\.\d+)?$/.test(key)) return Number(key);
            if (key === 'CarlosStageInFlight') return inFlight;
            assert(vars.has(key), key);
            return vars.get(key);
        };
        const jump = label => {
            assert(labels.has(label), label);
            return labels.get(label);
        };
        for (let pc = 0; pc < lines.length; pc++) {
            const [op, a, b, c, d] = lines[pc].split(/\s+/);
            if (op.endsWith(':')) continue;
            switch (op) {
                case 'Cast':
                case 'Assign':
                    if (a === 'CarlosStageInFlight') {
                        assert(guards.has('CarlosStage'));
                        inFlight = read(b);
                    } else vars.set(a, read(b));
                    break;
                case 'CompareEQ': vars.set(a, read(b) === read(c)); break;
                case 'Not': vars.set(a, !read(b)); break;
                case 'Jump': pc = jump(a); break;
                case 'JumpF': if (!read(a)) pc = jump(b); break;
                case 'JumpT': if (read(a)) pc = jump(b); break;
                case 'LockGuards':
                    assert(!guards.has(a), 'guard unexpectedly held');
                    guards.add(a);
                    break;
                case 'UnlockGuards': assert(guards.delete(a)); break;
                case 'Return': return;
                case 'CallStatic':
                    if (a === 'debug' && b === 'Trace') {
                        if (hasLogging) assert.equal(name, 'TraceDiagnostic');
                        messages.push(d === 'asMessage' ? read(d) : lines[pc].split('"')[1]);
                        break;
                    }
                    if (a === 'game' && b === 'GetPlayer') vars.set(c, 'player');
                    else {
                        assert(a.startsWith('bnt007_config_') && b === 'IsEnabled', lines[pc]);
                        vars.set(c, choices.has(a.slice('bnt007_config_'.length)));
                    }
                    break;
                case 'CallMethod':
                    if (b === 'self' && functions.has(a)) execute(a, lines[pc].split('"')[1]);
                    else if (a === 'GetValue') {
                        assert.equal(name, 'TraceDiagnostic');
                        assert.equal(read(b), 'loggingOption');
                        vars.set(c, option());
                    }
                    else if (a === 'UnregisterForAllRemoteEvents') registrations.clear();
                    else if (a === 'RegisterForRemoteEvent') {
                        registrations.add(read(d) + ":" + lines[pc].split('"')[1]);
                        vars.set(c, true);
                    } else if (a === 'IsInLocation') {
                        vars.set(c, location.includes(read(d)));
                    } else if (a === 'IsRunning') vars.set(c, running.has(read(b)));
                    else if (a === 'GetStageDone') vars.set(c, done.has(Number(d)));
                    else if (a === 'SetStage') {
                        const stage = Number(d);
                        assert(!done.has(stage), 'duplicate request');
                        requests.push(stage);
                        if ([220, 150, 450].includes(stage)) assert.equal(read(b), neonQuest);
                        if (stage === 400) {
                            assert.equal(read(b), hopeQuest);
                            assert.equal(guards.size, 0, 'guard held across latent SetStage');
                            assert(inFlight);
                            if (nested && !reentered) {
                                reentered = true;
                                execute('::remote_Actor_OnLocationChange');
                                assert.equal(requests.filter(value => value === 400).length, 1);
                            }
                        }
                        if (!fail) done.add(stage);
                        vars.set(c, !fail);
                    } else assert.fail(lines[pc]);
                    break;
                default: assert.fail(lines[pc]);
            }
        }
    }
    for (let iteration = 0; iteration < repeat; iteration++) execute(event);
    assert.equal(guards.size, 0);
    assert.equal(inFlight, false);
    return { done, requests, registrations, messages };
}

const carlos = new Set(['carlos']);
const hope = new Set([hopeQuest]);
const events = ['OnAliasInit', 'OnPlayerLoadGame', '::remote_Actor_OnLocationChange', '::remote_Quest_OnQuestStarted'];
for (const event of events) {
    const apply = (done, selection, location, running, options) =>
        runEvent(event, done, selection, location, running, options);
    const result = apply([999], carlos, ['Best Defense', 'HopeTown'], hope, { nested: true });
    assert.deepEqual(result.requests, [400]);
    assert.deepEqual(result.done, new Set([999, 400]));
    assert.deepEqual(apply(result.done, carlos, ['HopeTown'], hope).requests, []);
    assert.deepEqual(apply([], new Set(), ['HopeTown'], hope).requests, []);
    assert.deepEqual(apply([], carlos, ['Polvo'], hope).requests, []);
    assert.deepEqual(apply([], carlos, ['HopeTown'], new Set()).requests, []);
    assert.deepEqual(apply([], carlos, ['HopeTown'], hope, { missing: true }).requests, []);
    const failed = apply([], carlos, ['HopeTown'], hope, { fail: true, nested: true });
    assert.deepEqual(failed.requests, [400]);
    assert.equal(failed.done.has(400), false);
    assert.deepEqual(apply(failed.done, carlos, ['HopeTown'], hope).requests, [400]);
}
assert.deepEqual(runEvent('::remote_Quest_OnQuestStarted', [], carlos, ['HopeTown'], hope,
    { sender: 'unrelated' }).requests, []);
const registered = runEvent('OnAliasInit', [], carlos, ['Polvo'], hope);
assert.deepEqual(registered.registrations, new Set(['player:OnLocationChange', hopeQuest + ':OnQuestStarted']));
const mixed = new Set(['carlos', 'matias', 'kolman', 'boone', 'tevin', 'frank', 'anya', 'cornelius', 'warner']);
const allQuests = new Set([cityQuest, neonQuest, hopeQuest]);
for (const [location, stages] of [
    ['Neon', [100, 470, 190, 310, 350]], ['New Atlantis', [330, 300, 350]], ['HopeTown', [400]],
]) {
    assert.deepEqual(runEvent('OnPlayerLoadGame', [], mixed, [location], allQuests).requests, stages);
}
for (const [file, value] of [[process.argv[3], 'True'], [process.argv[4], 'False']]) {
    const disassembly = fs.readFileSync(file, 'utf8');
    assert.match(disassembly, new RegExp('Return ' + value + '\\s*;@line'));
}
if (expanded) {
    const candidates = [['newill', 220], ['sieghart', 150], ['saburo', 450]];
    const done = [999];
    const neon = new Set([neonQuest]);
    for (const [merchant, stage] of candidates) {
        const choice = new Set([merchant]);
        for (const event of events) {
            const apply = (initial, selection, location, running, extra) =>
                runEvent(event, initial, selection, location, running, { sender: neonQuest, ...extra });
            const result = apply(done, choice, ['Neon'], neon, { repeat: 2 });
            assert.deepEqual(result.requests, [stage]);
            assert.deepEqual(result.done, new Set([999, stage]));
            assert.deepEqual(apply(result.done, choice, ['Neon'], neon).requests, []);
            assert.deepEqual(apply(done, new Set(), ['Neon'], neon).requests, []);
            assert.deepEqual(apply(done, choice, ['HopeTown'], neon).requests, []);
            assert.deepEqual(apply(done, choice, ['Neon'], new Set()).requests, []);
            assert.deepEqual(apply(done, choice, ['Neon'], neon, { fail: true, repeat: 2 }).requests,
                [stage, stage]);
        }
        const readiness = runEvent('OnAliasInit', [], choice, ['Space'], new Set());
        assert.deepEqual(readiness.registrations, new Set(['player:OnLocationChange', neonQuest + ':OnQuestStarted']));
        for (const [index, state] of ['True', 'False'].entries()) {
            const file = process.argv[6 + candidates.findIndex(([name]) => name === merchant) * 2 + index];
            assert.match(fs.readFileSync(file, 'utf8'), new RegExp('Return ' + state + '\\s*;@line'));
        }
    }
    const choices = new Set([...mixed, ...candidates.map(([merchant]) => merchant)]);
    assert.deepEqual(runEvent('OnPlayerLoadGame', [], choices, ['Neon'], allQuests).requests,
        [100, 470, 190, 310, 350, 220, 150, 450]);
    console.log('PASS: each new merchant in isolation and mixed, exact writes, readiness, guards, retries, and shipped On/Off PEX.');
}
console.log('PASS: shipped coordinator bytecode readiness, exact stage, failure retry, reentry during SetStage, registration and legacy mixed selections.');

if (hasLogging) {
    assert.equal((assembly.match(/\bCallStatic debug Trace\b/g) || []).length, 1);
    assert.equal((assembly.match(/\bCallMethod TraceDiagnostic\b/g) || []).length, expanded ? 40 : 31);
    for (const [location, stages] of [
        ['Neon', [100, 470, 190, 310, 350]], ['New Atlantis', [330, 300, 350]], ['HopeTown', [400]],
    ]) {
        for (const fail of [true, false]) {
            const execute = options => runEvent('OnPlayerLoadGame', [], mixed, [location], allQuests, { fail, ...options });
            const off = execute({});
            assert.deepEqual(off.requests, stages);
            assert.deepEqual(off.messages, []);
            for (const options of [{ missingOption: true }, { option: () => NaN }, { option: () => -1 }, { option: () => 2 }]) {
                assert.deepEqual(execute(options), off);
            }
            const on = execute({ option: () => 1 });
            assert.deepEqual({ ...on, messages: [] }, off);
            assert.equal(on.messages.length, stages.length * 2);
            assert(on.messages.every(message => /^BNT0/.test(message)));
        }
    }
    const values = [0, 0, 1, 1, 0, 0];
    const toggled = runEvent('OnPlayerLoadGame', [], carlos, ['HopeTown'], hope,
        { fail: true, repeat: 3, option: () => values.shift() });
    assert.equal(values.length, 0);
    assert.deepEqual(toggled.requests, [400, 400, 400]);
    assert.equal(toggled.messages.length, 2);
    assert.match(toggled.messages[1], /request failed/);
    console.log('PASS: compiled trace routing, default Off, live-value switching model, missing/invalid fail-off, and stage execution invariance.');
}
