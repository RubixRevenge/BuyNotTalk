'use strict';

const assert = require('node:assert/strict');
const { createHash } = require('node:crypto');
const fs = require('node:fs');
const path = require('node:path');

const [archiveRoot, nativeBinding, evidencePath, regionalBaseline, scratchRoot, supersededMaps, qualificationMode] = process.argv.slice(2);
const native = require(nativeBinding);
const normalize = name => name.replaceAll('\\', '/').toLowerCase();
const wenPlugin = 'buynottalk-wen.esm';
const veronica='buynottalk-veronica.esm';
const optionalPlugins = [wenPlugin,veronica];
const optionalMasks = [256,32768];
const optionalSources = ['wen/' + wenPlugin,'veronica/'+veronica];
const integrated=qualificationMode==='--shinya';
const shinya='buynottalk-shinya.esm';
const bit=1<<20;
if(integrated){
    optionalPlugins.push(shinya);
    optionalMasks.push(bit);
    optionalSources.push('shinya/'+shinya);
}
const keyMode = integrated || qualificationMode === '--key';
const expanded = keyMode || qualificationMode === '--neon-expansion';
const allOn = integrated ? 2097151 : keyMode ? 1048575 : expanded ? 65535 : 1023;
const addedBits = keyMode ? [16,17,18,19] : [13, 14];
const addedNames = keyMode ? ['Aludra','Radley','Jasmine','Samina'] : ['Moore', 'Lon'];
assert([undefined, '--shinya', '--key', '--logging', '--public', '--licensed-public', '--neon-expansion'].includes(qualificationMode));
const logging = qualificationMode === '--logging';
const notices = (qualificationMode === '--licensed-public' || expanded)
    ? ['license.txt', 'distribution-notice.txt', 'third-party-notices.txt'] : [];
const coordinator = 'bnt001_matiasplayeraliasscript.pex';
const regions = ['New Atlantis', 'Neon', 'HopeTown', 'Red Mile'];
if (keyMode) regions.push('The Key');
const order = ['Matias', 'Kolman', 'Boone', 'Tevin', 'Frank', 'Anya', 'Cornelius', 'Warner', 'Carlos'];
if (expanded) order.push('Newill','Sieghart','Saburo','Moore','Lon');
if (keyMode) order.push(...addedNames);
const scripts = order.map(name => 'bnt007_config_' + name.toLowerCase() + '.pex');
const files = fs.readdirSync(archiveRoot, { recursive: true, withFileTypes: true })
    .filter(entry => entry.isFile())
    .map(entry => path.relative(archiveRoot, path.join(entry.parentPath, entry.name)));
const cache = new Map(files.map(name => [normalize(name), fs.readFileSync(path.join(archiveRoot, name))]));
const expectedEntries = ['buynottalk.esm', 'fomod/info.xml', 'fomod/moduleconfig.xml', ...optionalSources, 'scripts/' + coordinator];
expectedEntries.push(...notices);
for (const script of scripts) expectedEntries.push('off/' + script, 'on/' + script);
assert.deepEqual([...cache.keys()].sort(), expectedEntries.sort());

assert.equal(cache.size, files.length, 'case-insensitive source collision');
const hashes = new Map([...cache].map(([name, bytes]) => [name, createHash('sha256').update(bytes).digest('hex')]));
const fileSystem = new native.FileSystem(
    (name, offset, length) => {
        const bytes = cache.get(normalize(name));
        return bytes ? bytes.subarray(offset, length < 0 ? undefined : offset + length) : null;
    },
    name => files.filter(file => !name || normalize(file).startsWith(normalize(name) + '/')),
    name => {
        const prefix = name ? normalize(name) + '/' : '';
        const relative = files.map(normalize).filter(file => file.startsWith(prefix)).map(file => file.slice(prefix.length));
        return [...new Set(relative.filter(file => file.includes('/')).map(file => file.split('/')[0]))];
    },
);

async function install(mode, mask) {
    let select, proceed, busy = false, action = 0;
    const visited = [];
    const installer = new native.ModInstaller(
        () => [], () => '2.8.1', () => '1.0.0', () => '0.0.0',
        (_name, _image, choose, advance) => { select = choose; proceed = advance; },
        () => {},
        (steps, current) => {
            if (busy) return; // Selection can synchronously refresh the current page.
            busy = true;
            try {
                assert.deepEqual(steps.map(step => step.name), regions);
                const step = steps[current];
                assert.equal(step.visible, true);
                const [group] = step.optionalFileGroups.group;
                assert.equal(step.optionalFileGroups.group.length, 1);
                const merchantBits = [[5, 6, 7, 8], [0, 1, 2, 3, 4, 10,11,12,13,15], [9], [14], integrated ? [...addedBits,20] : addedBits][current];
                assert.equal(group.type, 'SelectAny');
                assert.equal(group.options.length, merchantBits.length);
                assert(group.options.every(option => option.type === 'Recommended'));
                if (current === 0) assert.match(group.options[3].name, /^Wen Tseng/);
                if (expanded && current === 1) {
                    const names = ['James Newill', 'Dietrich Sieghart', 'Saburo Okadigbo','Franchesca Moore','Veronica Young'];
                    names.forEach((name, index) => assert(group.options[5 + index].name.startsWith(name + ' — ')));
                }
                if (current === 4) assert.deepEqual(group.options.map(o=>o.name.split(' — ')[0]),['Aludra Tahan','Radley Jaso','Jasmine Durand','Samina Mizrah',...(integrated?['Shinya Voss']:[])]);
                if (current === 3) assert.match(group.options[0].name,/^Lon Anderssen/);
                if (current === 2) assert.match(group.options[0].name, /^Carlos Shenton/);
                if (mode !== 'defaults') {
                    const selection = mode === 'backtrack' && current === 1 && action === 1
                        ? allOn : mask;
                    select(step.id, group.id, group.options
                        .filter((_option, index) => selection & (1 << merchantBits[index]))
                        .map(option => option.id));
                }
                const goBack = mode === 'backtrack' && current === 2 && action === 2;
                visited.push(current);
                action++;
                setImmediate(() => proceed(!goBack, current));
            } catch (error) {
                console.error(mode, mask, current, error);
                process.exit(1);
            } finally {
                busy = false;
            }
        },
    );
    fileSystem.setCallbacks();
    const result = await installer.install(files, ['^fomod/'], '', '', null, false, true);
    assert.deepEqual(visited, (mode === 'backtrack' ? [0, 1, 2, 1, 2, 3] : [0, 1, 2, 3]).concat(keyMode ? [4] : []));
    const expected = new Map([['buynottalk.esm', 'buynottalk.esm'], ['scripts/' + coordinator, 'scripts/' + coordinator]]);
    scripts.forEach((name, i) => expected.set('scripts/' + name, (mask & (1 << (i >= 14 ? i + 2 : i >= 8 ? i + 1 : i)) ? 'on/' : 'off/') + name));
    optionalPlugins.forEach((name, index) => {
        if (mask & optionalMasks[index]) expected.set(name, optionalSources[index]);
    });
    const copies = result.instructions.filter(instruction => instruction.type === 'copy');
    assert.equal(copies.length, expected.size);
    assert.equal(new Set(copies.map(instruction => normalize(instruction.destination))).size, expected.size);
    assert(result.instructions.every(instruction => ['copy', 'enableallplugins'].includes(instruction.type)));
    return {
        mode,
        mask,
        visited,
        activationInstructions: result.instructions.filter(instruction => instruction.type === 'enableallplugins'),
        files: copies.map(instruction => {
            const destination = normalize(instruction.destination);
            const source = normalize(instruction.source);
            assert.equal(source, expected.get(destination));
            assert(hashes.has(source));
            return { destination, source, sha256: hashes.get(source) };
        }),
    };
}
const watchdog = setTimeout(() => { console.error('FOMOD engine callback timed out'); process.exit(1); }, 60000);

(async () => {
    assert(native.ModInstaller.testSupported(files, ['XmlScript']).supported);
    const changed = new Set(integrated ? [] : expanded ? ['scripts/' + coordinator] : logging ? ['buynottalk.esm', 'scripts/' + coordinator] : qualificationMode === '--public' ? ['buynottalk.esm'] : []);
    for (const source of cache.keys()) {
        if (source.startsWith('fomod/') || notices.includes(source)) continue;
        if (!keyMode && source === optionalSources[1]) continue;
        if (integrated && source === optionalSources[2]) continue;
        if (!integrated && expanded && addedNames.some(name => source.endsWith('_' + name.toLowerCase() + '.pex'))) continue;
        const baselineBytes = fs.readFileSync(path.join(regionalBaseline, source));
        const baselineHash = createHash('sha256').update(baselineBytes).digest('hex');
        if (changed.has(source)) assert.notEqual(hashes.get(source), baselineHash, source);
        else assert.equal(hashes.get(source), baselineHash, source);
    }
    const masks = new Set([0, allOn, 0x155, 0x2aa, 0x5555, 0xaaaa, 0x6000, 0xa000, 0xc000, 0xe000]);
    for (let i = 0; i < (keyMode ? 20 : expanded ? 16 : 10); i++) {
        masks.add(1 << i);
        masks.add(allOn ^ (1 << i));
    }
    if (expanded) for (const prior of JSON.parse(fs.readFileSync(supersededMaps, 'utf8'))) {
        if (prior.mode === 'fresh') masks.add(prior.mask);
    }
    for(let i=0;i<8;i++)masks.add(i<<13);
    if (keyMode) for(let i=0;i<16;i++) {
        for (const old of [0,0x5555,0xaaaa,0xffff]) masks.add((i<<16)|old);
    }
    if (integrated) {
        for(const mask of [...masks]) { masks.add(mask|bit); masks.add(mask & ~bit); }
        assert.equal(masks.size,286);
    }
    const results = [];
    for (const mask of masks) results.push(await install('fresh', mask));
    results.push(await install('defaults', allOn));
    results.push(await install('backtrack', allOn ^ 1));
    for(const run of results) assert.equal(run.activationInstructions.length,1);
    const maps = m=>results.find(run=>run.mode==='fresh' && run.mask===m).files;
    if(integrated){
        for (const mask of masks) if(!(mask&bit)){
            const on=maps(mask|bit),off=maps(mask);
            assert.deepEqual(on.filter(f=>f.destination!==shinya),off);
            assert.equal(on.filter(f=>f.destination===shinya).length,1);
            assert(!off.some(f=>f.destination===shinya));
        }
        for(const old of [0,0x5555,0xaaaa,0xffff]) for(let m=0;m<32;m++)assert(masks.has((m<<16)|old));
        console.log('PASS 143 Shinya pairs including 32 combinations across four legacy patterns.');
    }
    assert.deepEqual(maps(32768).filter(f=>f.destination!==veronica),maps(0));
    assert.deepEqual(results.find(run=>run.mode==='defaults').files,maps(allOn));
    const carlosDestination = 'scripts/bnt007_config_carlos.pex';
    const carlosOn = results.find(run => run.mode === 'fresh' && run.mask === allOn);
    const carlosOff = results.find(run => run.mode === 'fresh' && run.mask === (allOn ^ 512));
    assert.deepEqual(carlosOn.files.filter(file => file.destination !== carlosDestination),
        carlosOff.files.filter(file => file.destination !== carlosDestination));
    if (expanded) addedBits.forEach((bit, index) => {
        const destination = 'scripts/bnt007_config_' + addedNames[index].toLowerCase() + '.pex';
        const byMask = mask => results.find(run => run.mode === 'fresh' && run.mask === mask);
        for (const [selected, deselected] of [[1 << bit, 0], [allOn, allOn ^ (1 << bit)]]) {
            const left = byMask(selected).files;
            const right = byMask(deselected).files;
            assert.deepEqual(left.filter(file => file.destination !== destination),
                right.filter(file => file.destination !== destination));
            assert.notEqual(left.find(file => file.destination === destination).sha256,
                right.find(file => file.destination === destination).sha256);
        }
    });
    const enabled = results.find(result => result.mask === allOn);
    assert.equal(enabled.activationInstructions.length, 1);
    for (let index = 0; index < optionalPlugins.length; index++) {
        const name = optionalPlugins[index];
        const disabled = results.find(result => result.mask === (allOn ^ optionalMasks[index]));
        assert.deepEqual(disabled.files, enabled.files.filter(file => file.destination !== name));
    }

    // Exercise actual native copy maps against a disposable materialized mod tree.
    // Directory replacement models manager semantics without opening or altering Vortex.
    fs.mkdirSync(scratchRoot);
    let current = path.join(scratchRoot, 'active');
    fs.mkdirSync(current);
    const priorResults = JSON.parse(fs.readFileSync(supersededMaps, 'utf8'));
    const orderByDestination = files => [...files].sort((a, b) => a.destination.localeCompare(b.destination));
    if (expanded) {
        for (const prior of priorResults) {
            const run = results.find(result => result.mode === prior.mode && result.mask === prior.mask)
                ?? results.find(result => result.mode === prior.mode && result.mask === (prior.mask | (integrated ? bit : keyMode ? 15 << 16 : 7 << 13)));
            assert(run, `Missing released regression: ${prior.mode} ${prior.mask}`);
            const legacy = integrated ? run.files.filter(file=>file.destination!==shinya) : run.files.filter(file => (keyMode || file.destination !== veronica) && !addedNames.some(name =>
                file.source.endsWith('_' + name.toLowerCase() + '.pex')));
            const expected = prior.files.map(file =>
                changed.has(file.source) ? { ...file, sha256: hashes.get(file.source) } : file);
            assert.deepEqual(orderByDestination(legacy), orderByDestination(expected));
            assert.deepEqual(run.activationInstructions, prior.activationInstructions);
        }
    }
    for (const run of expanded ? [] : results) {
        const prior = run.mode === 'backtrack'
            ? results.find(result => result.mode === 'fresh' && result.mask === run.mask)
            : priorResults.find(result => result.mode === run.mode && result.mask === run.mask);
        assert(prior);
        const expectedFiles = prior.files.map(file =>
            changed.has(file.source) ? { ...file, sha256: hashes.get(file.source) } : file);
        assert.deepEqual(orderByDestination(run.files), orderByDestination(expectedFiles));
        assert.deepEqual(run.activationInstructions, prior.activationInstructions);
    }
    const previous = priorResults.find(run => run.mode === 'defaults');
    for (const file of previous.files) {
        const bytes = fs.readFileSync(path.join(regionalBaseline, file.source));
        assert.equal(createHash('sha256').update(bytes).digest('hex'), file.sha256);
        const destination = path.join(current, file.destination);
        fs.mkdirSync(path.dirname(destination), { recursive: true });
        fs.writeFileSync(destination, bytes);
    }
    assert(!fs.existsSync(path.join(current, 'buynottalk-carlos.esm')));
    for (const [index, mask] of (integrated ? [allOn, allOn^bit, bit, 0, allOn] : [allOn, allOn ^ 32768, 32768, 0, allOn]).entries()) {
        const next = path.join(scratchRoot, `replacement-${index}`);
        const result = results.find(run => run.mode === 'fresh' && run.mask === mask);
        for (const file of result.files) {
            const destination = path.join(next, file.destination);
            fs.mkdirSync(path.dirname(destination), { recursive: true });
            fs.writeFileSync(destination, cache.get(file.source));
            assert.equal(createHash('sha256').update(fs.readFileSync(destination)).digest('hex'), file.sha256);
        }
        if (current) fs.renameSync(current, path.join(scratchRoot, `prior-${index}`));
        current = path.join(scratchRoot, 'active');
        fs.renameSync(next, current);
        assert.deepEqual(fs.readdirSync(current).filter(name => name.endsWith('.esm')).sort(),
            ['buynottalk.esm', ...optionalPlugins.filter((_,i)=>mask&optionalMasks[i])].sort());
    }
    fs.writeFileSync(evidencePath, JSON.stringify(results, null, 2));
    console.log(`PASS: ${masks.size} targeted configurations, defaults, backward deselection, baseline copy rules and unrelated payload bytes preserved and selected/off/selected file-tree replacement.`);
    clearTimeout(watchdog);
    process.exit(0);
})().catch(error => { console.error(error); process.exit(1); });
