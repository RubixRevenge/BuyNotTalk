'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');

const assembly = fs.readFileSync(process.argv[2], 'utf8');
assert.doesNotMatch(assembly,/config_emiko|CallMethod SetStage .* 180\b/i);
const functions = new Map();
for (const [, name, body] of assembly.matchAll(/^\s*\.function (\S+)[^\r\n]*\r?\n([\s\S]*?)^\s*\.endFunction/gm)) {
    const code = body.match(/\.code\s*\r?\n([\s\S]*?)\.endCode/)?.[1];
    if (code === undefined) continue;
    const lines = code.trim().split(/\r?\n/).map(line => line.split(' ;@line')[0].trim());
    functions.set(name, lines.filter(Boolean));
}

const keyForms=new Map([[0x15358,'KeyQuest'],[0x1535a,'Key'],[0x192d2,'CF02'],[0x23c6f1,'CF04']]);
const taiyo='Taiyo';
const red = 'DialogueRedMile';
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
function runEvent(event, initial, choices, location, running, { completed=[], stageEvent=1800, noCommit=0, alias=true, actor=true, failAt = 0, missingForm = 0, fail = false, nested = false, missing = false, sender = hopeQuest, option = () => 0, missingOption = false, repeat = 1 } = {}) {
    const done = new Set(initial);
    const requests = [];
    const messages = [];
    const registrations = new Set();

    const guards = new Set();
    let inFlight = false;
    const shared={MerchantBusy:false,MerchantPending:false};
    let evp=0;
    let reentered = false;

    function execute(name, message) {
        const lines = functions.get(name);
        assert(lines, name);
        const labels = new Map(lines.flatMap((line, i) => line.endsWith(':') ? [[line.slice(0, -1), i]] : []));
        const vars = new Map([
            [cityQuest, cityQuest], [neonQuest, neonQuest], [hopeQuest, missing ? null : hopeQuest],
            ['::DiagnosticLogging_var', missingOption ? null : 'loggingOption'], ['asMessage', message],
            ...locationProperties, ['auiStageID',stageEvent], ['akSender', sender], ['None', null], ['True', true], ['False', false],
        ]);
        const read = key => {
            if (/^-?\d+(\.\d+)?$/.test(key)) return Number(key);
            if(Object.hasOwn(shared,key))return shared[key];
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
                    if(Object.hasOwn(shared,a)){
                        assert(guards.has('MerchantStages')); shared[a]=read(b);
                    } else if (a === 'CarlosStageInFlight') {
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
                    if (a === 'game' && b === 'GetForm') {
                        if(keyForms.has(+d)){vars.set(c,+d===missingForm?null:keyForms.get(+d));break;}
                        assert([0x2b2c2b,0x2ce0c9,0x27a4f0,0x27a9a2].includes(+d));
                        vars.set(c, +d === missingForm ? null : +d===0x27a4f0?taiyo:+d===0x27a9a2?'Store':+d === 0x2b2c2b ? red : 'Red Mile');
                    } else if(a==='game' && b==='IsPluginInstalled'){
                        assert.equal(d,'"BuyNotTalk-Veronica.esm"');vars.set(c,choices.has('veronica'));
                    } else if (a === 'game' && b === 'GetPlayer') vars.set(c, 'player');
                    else {
                        assert(a.startsWith('bnt007_config_') && b === 'IsEnabled', lines[pc]);
                        vars.set(c, choices.has(a.slice('bnt007_config_'.length)));
                    }
                    break;
                case 'CallMethod':
                    if (b === 'self' && functions.has(a)) execute(a, lines[pc].split('"')[1]);
                    else if(a==='GetAlias'){
                        assert.equal(read(b),taiyo);assert.equal(+d,4);vars.set(c,alias?'alias':null);
                    } else if(a==='GetActorReference'){
                        assert.equal(read(b),'alias');vars.set(c,actor?'customer':null);
                    } else if(a==='EvaluatePackage'){
                        assert.equal(guards.size,0);assert.equal(read(b),'customer');assert.equal(read(d),false);
                        assert(done.has('T150'));evp++;
                    } else if (a === 'GetValue') {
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
                    else if (a === 'IsCompleted') {
                        assert(['CF02','CF04'].includes(read(b)));vars.set(c,completed.includes(read(b)));
                    } else if (a === 'GetStageDone') vars.set(c, done.has(read(b)==='CF02'?'C'+d:read(b)==='KeyQuest'?'K'+d:read(b)===taiyo?'T'+d:Number(d)));
                    else if (a === 'SetStage') {
                        const stage = Number(d);
                        assert.equal(guards.size,0,'latent call under guard');
                        const id=read(b)==='KeyQuest'?'K'+d:read(b)===taiyo?'T'+d:stage;
                        assert(!done.has(id),'duplicate request');
                        requests.push(id);
                        if(read(b)==='KeyQuest'){
                            assert([500,400,300,800].includes(stage));
                            assert.equal(name,'ApplyKeyStages');
                        }else if(read(b)===taiyo){
                            assert([150,200].includes(stage));
                            if(stage===200)assert(done.has('T150'));
                        }else{

                        if ([220, 150, 450, 600].includes(stage)) assert.equal(read(b), neonQuest);
                        if ([201,200].includes(stage)) assert.equal(read(b),red);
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
                        }
                        if (nested===id && !reentered && id!==400){
                            reentered=true;execute('::remote_Actor_OnLocationChange');
                        }
                        if (!fail && id !== failAt && id!==noCommit) done.add(id);
                        vars.set(c, !fail && id !== failAt);
                    } else assert.fail(lines[pc]);
                    break;
                default: assert.fail(lines[pc]);
            }
        }
    }
    for (let iteration = 0; iteration < repeat; iteration++) execute(event);
    assert.equal(guards.size, 0);
    assert.equal(inFlight, false);
    assert(!shared.MerchantBusy && !shared.MerchantPending);
    return { done, requests, registrations, messages,evp };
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
    const candidates = [['newill', 220], ['sieghart', 150], ['saburo', 450], ['moore',600]];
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
        [100, 470, 190, 310, 350, 220, 150, 450, 600]);
    console.log('PASS: each new merchant in isolation and mixed, exact writes, readiness, guards, retries, and shipped On/Off PEX.');
}
console.log('PASS: shipped coordinator bytecode readiness, exact stage, failure retry, reentry during SetStage, registration and legacy mixed selections.');

if (hasLogging) {
    assert.equal((assembly.match(/\bCallStatic debug Trace\b/g) || []).length, 1);
    assert.equal((assembly.match(/\bCallMethod TraceDiagnostic\b/g) || []).length, process.argv[17]==='--key' ? 60 + 4 * 3 + 2 : expanded ? 60 : 31);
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

for (const event of events) {
    const lon = new Set(['lon']);
    const apply = (initial=[],extra={},choices=lon,location=['Red Mile'],running=new Set([red])) =>
        runEvent(event,initial,choices,location,running,{sender:red,repeat:2,...extra});
    assert.deepEqual(apply().requests,[201,200]);
    assert.deepEqual(apply([201]).requests,[200]);
    assert.deepEqual(apply([200]).requests,[]);
    assert.deepEqual(apply([],{failAt:201}).requests,[201,201]);
    const partial = apply([],{failAt:200});
    assert.deepEqual(partial.requests,[201,200,200]);
    assert.deepEqual(apply(partial.done).requests,[200]);
    for (const id of [0x2b2c2b,0x2ce0c9]) assert.deepEqual(apply([],{missingForm:id}).requests,[]);
    assert.deepEqual(apply([],{},mixed).requests,[]);
    assert.deepEqual(apply([],{},lon,['Space']).requests,[]);
    assert.deepEqual(apply([],{},lon,['Red Mile'],new Set()).requests,[]);
    assert.deepEqual(apply().messages,[]);
    assert.equal(apply([],{option:()=>1}).messages.length,4);
    if(event.startsWith('On'))assert.deepEqual(apply().registrations,new Set(['player:OnLocationChange',red+':OnQuestStarted']));
}
for (const [index,value] of ['True','False'].entries()) assert.match(fs.readFileSync(process.argv[14+index],'utf8'),new RegExp('Return '+value+'\\s*;@line'));
console.log('PASS: Lon phase order, isolation, registration, partial failure, retry, idempotence and logging.');

for (const [key,stage] of [['moore',600]]) {
    const invoke = options => runEvent('OnPlayerLoadGame',[455,620,222],new Set([key]),['Neon'],new Set([neonQuest]),options);
    const on=invoke({option:()=>1});
    assert.deepEqual(on.requests,[stage]);
    assert.deepEqual(on.done,new Set([455,620,222,stage]));
    assert.equal(on.messages.length,2);
    assert.equal(invoke({}).messages.length,0);
    assert.equal(invoke({option:()=>1,fail:true}).messages.length,2);
}
for (let mask=0;mask<4;mask++) {
    const keys=new Set(['moore','lon'].filter((_,i)=>mask&(1<<i)));
    const play=place=>runEvent('OnPlayerLoadGame',[],keys,[place],new Set([neonQuest,red]),{repeat:2}).requests;
    assert.deepEqual(play('Neon'),[600].filter((_,i)=>mask&(1<<i)));
    assert.deepEqual(play('Red Mile'),mask&2?[201,200]:[]);
    assert.deepEqual(play('Space'),[]);
}
console.log('PASS: all four new script combinations by location, Neon diagnostic and unrelated-stage controls.');
for(const event of events){
 const apply=(initial=[],options={},choices=['veronica'],place=['Store'],quests=[taiyo])=>
    runEvent(event,initial,new Set(choices),place,new Set(quests),{repeat:2,sender:taiyo,...options});
 const result=apply();
 assert.deepEqual(result.requests,['T150','T200']);assert.equal(result.evp,1);
 if(event.startsWith('On'))assert.deepEqual(result.registrations,new Set(['player:OnLocationChange',taiyo+':OnQuestStarted']));
 assert.deepEqual(apply(['T100']).requests,[]);
 assert.deepEqual(apply(['T150']).requests,['T200']);
 assert.deepEqual(apply(['T200']).requests,['T150']);
 assert.deepEqual(apply(['T150','T200']).requests,[]);
 for(const opts of [{missingForm:0x27a4f0},{missingForm:0x27a9a2},{alias:false},{actor:false}])assert.deepEqual(apply([],opts).requests,[]);
 assert.deepEqual(apply([],{},[]).requests,[]);
 assert.deepEqual(apply([],{},['veronica'],['Neon']).requests,[]);
 assert.deepEqual(apply([],{},['veronica'],['Store'],[]).requests,[]);
 for(const key of ['failAt','noCommit']){
  const failed=apply([],{[key]:'T150'});
  assert.deepEqual(failed.requests,['T150','T150']);assert.equal(failed.evp,0);
  const partial=apply([],{[key]:'T200'});
  assert.deepEqual(partial.requests,['T150','T200','T200']);assert.equal(partial.evp,1);
  assert.deepEqual(apply(partial.done).requests,['T200']);
 }
 for(const id of ['T150','T200'])assert.deepEqual(apply([],{nested:id}).requests,['T150','T200']);
 assert.deepEqual(apply([],{option:()=>1}).messages.length,4);
 assert.deepEqual(apply([],{},['veronica','sieghart'],['Store','Neon'],[neonQuest,taiyo]).requests,['T150','T200',150]);
 const lon=(opts,done=[])=>apply(done,{sender:red,...opts},['lon'],['Red Mile'],[red]);
 assert.deepEqual(lon({noCommit:201}).requests,[201,201]);
 assert.deepEqual(lon({noCommit:200}).requests,[201,200,200]);
 assert.deepEqual(lon({},[200,201]).requests,[]);
 for(const id of [201,200])assert.deepEqual(lon({nested:id}).requests,[201,200]);
}
console.log('PASS: Taiyo identity, package evaluation, shared stage numbers, missing inputs, queued vanilla guard, nested events, unconfirmed writes, recovery and Lon predecessor verification.');

// Use the same bit order as the actual installer and distinguish equal stage IDs on different quests.
const rows=JSON.parse(fs.readFileSync(process.argv[16],'utf8'));
for(let mask=0;mask<8;mask++){
 const row=rows.find(r=>r.mode==='fresh' && r.mask===(mask<<13));
 assert(row);
 const selection=new Set(row.files.filter(f=>f.source.startsWith('on/')).map(f=>f.source.slice('on/bnt007_config_'.length,-4)));
 if(row.files.some(f=>f.destination==='buynottalk-veronica.esm'))selection.add('veronica');
 const actual=(place,quests)=>runEvent('OnPlayerLoadGame',[],selection,place,new Set(quests),{repeat:2}).requests;
 const neon=[600].filter((_,i)=>mask&(1<<i));
 assert.deepEqual(actual(['Store','Neon'],[taiyo,neonQuest,red]),[...(mask&4?['T150','T200']:[]),...neon]);
 assert.deepEqual(actual(['Red Mile'],[taiyo,neonQuest,red]),mask&2?[201,200]:[]);
 assert.deepEqual(actual(['Neon'],[neonQuest]),neon);
 assert.deepEqual(actual(['Space'],[taiyo,neonQuest,red]),[]);
}
console.log('PASS: all 8 new merchant combinations from native copy maps, including store in Neon.');

if (process.argv[17]==='--key') {
 const ids=['K500','K400','K300','K800'];
 const names=['aludra','radley','jasmine','samina'];
 const run=(options={},done=['C1800'],selection=names,here=['Key'],running=['KeyQuest'],event='OnPlayerLoadGame') =>
   runEvent(event,done,new Set(selection),here,new Set(running),options);
 assert.equal(rows.length,process.argv[18]==='--shinya'?288:145);
 for(const row of rows){
   const selected=row.files.filter(f=>f.source.startsWith('on/')).map(f=>f.source.slice('on/bnt007_config_'.length,-4));
   if(row.mask&32768)selected.push('veronica');
   const expect=ids.filter((_,i)=>row.mask&(1<<(16+i)));
   const outcome=run({repeat:2},undefined,selected);
   assert.deepEqual(outcome.requests,expect);
   for(const reg of ['CF02:OnStageSet','KeyQuest:OnQuestStarted'])assert.equal(outcome.registrations.has(reg),!!expect.length);
   assert.deepEqual(run({},[],selected).requests,[]);
   assert.deepEqual(run({completed:['CF04']},undefined,selected).requests,expect.filter(x=>x!=='K300'));
   assert.deepEqual(run({},outcome.done,selected).requests,[]);
   for(const place of ['Neon','New Atlantis','HopeTown','Red Mile','Store','Space']){
     const other=selected.filter(x=>!names.includes(x));
     const play=sel=>run({},['C1800'],sel,[place],[cityQuest,neonQuest,hopeQuest,red,taiyo,'KeyQuest']).requests;
     assert.deepEqual(play(selected),play(other));
   }
 }
 for(const [event,sender] of [['OnAliasInit',''],['::remote_Actor_OnLocationChange','player'],['::remote_Quest_OnQuestStarted','KeyQuest'],['::remote_Quest_OnStageSet','CF02']]){
   assert.deepEqual(run({sender},undefined,names,['Key'],['KeyQuest'],event).requests,ids);
 }
 for(const opts of [{sender:'CF02',stageEvent:1700},{sender:'CF04'}])
   assert.deepEqual(run(opts,undefined,names,['Key'],['KeyQuest'],'::remote_Quest_OnStageSet').requests,[]);
 assert.deepEqual(run({completed:['CF02']},[]).requests,ids);
 assert.deepEqual(run({},[300,400,500,800,'C1800']).requests,ids);
 assert.deepEqual(run({},undefined,names,['Key'],[]).requests,[]);
 for(const missingForm of keyForms.keys())assert.deepEqual(run({missingForm}).requests,missingForm===0x23c6f1?['K500','K400','K800']:[]);
 for(const id of ids){
   assert.deepEqual(run({nested:id}).requests,ids);
   for(const fault of ['failAt','noCommit']){
     const result=run({[fault]:id,option:()=>1});
     assert(result.messages.some(m=>m.includes(id.slice(1)+' request failed')));
     assert.deepEqual(run({},result.done).requests,[id]);
   }
 }
 console.log('PASS Key: '+rows.length+' native selections, isolated legacy behavior, first arrival, CF04, quest identity, missing inputs, nested events, failed and unconfirmed writes, retry.');
}
