// node docs/sources/art/ManorDigits.mjs
// Reuse the project's TrueType headers and rectangle contour encoding.
import { readFileSync, writeFileSync } from 'node:fs';
const folder = new URL('../../../Assets/_Project/UI/Fonts/', import.meta.url);
const template = readFileSync(new URL('ManorSymbols.ttf', folder));
const tables = {};
for (let i = 12; i < 12 + 16 * template.readUInt16BE(4); i += 16) {
    const start = template.readUInt32BE(i + 8);
    tables[template.toString('ascii', i, i + 4)] =
        template.subarray(start, start + template.readUInt32BE(i + 12));
}

// Each hexadecimal row uses five bits, from left to right.
const patterns = {
    '0': '0e 11 11 11 11 11 0e',
    '1': '04 0c 04 04 04 04 0e',
    '2': '0e 11 01 02 04 08 1f',
    '3': '1e 01 01 0e 01 01 1e',
    '4': '02 06 0a 12 1f 02 02',
    '5': '1f 10 10 1e 01 11 0e',
    '6': '0e 10 10 1e 11 11 0e',
    '7': '1f 01 02 04 08 08 08',
    '8': '0e 11 11 0e 11 11 0e',
    '9': '0e 11 11 0f 01 01 0e',
    '+': '00 04 04 1f 04 04 00',
    '−': '00 00 00 1f 00 00 00',
    '-': '00 00 00 0e 00 00 00',
    '/': '01 01 02 04 08 10 10',
    '×': '00 11 0a 04 0a 11 00',
    '%': '19 19 02 04 08 13 13',
    '.': '00 00 00 00 00 0c 0c',
};
const words = (...values) => {
    const b = Buffer.alloc(values.length * 2);
    values.forEach((v, i) => b.writeUInt16BE(v & 65535, i * 2));
    return b;
};
const long = v => words(v >>> 16, v);
const join = Buffer.concat;
const pad = b => join([b, Buffer.alloc(-b.length & 3)]);
const chars = Object.keys(patterns).sort();
const metrics = [], offsets = [];
let length = 0;
function glyph(pattern) {
    const points = [];
    const rows = pattern.split(' ').map(row => parseInt(row, 16));
    rows.forEach((bits, row) => {
        for (let col = 0; col < 5; col++) {
            if (!(bits & (16 >> col))) continue;
            const left = 48 + col * 96, bottom = (6 - row) * 96;
            while (bits & (8 >> col)) col++;
            const right = 48 + (col + 1) * 96;
            points.push([left,bottom], [left,bottom+96], [right,bottom+96], [right,bottom]);
        }
    });
    const xs = points.map(p => p[0]), ys = points.map(p => p[1]);
    const deltas = a => words(...a.map((v,i) => v - (a[i-1] ?? 0)));
    const n = points.length / 4;
    const data = pad(join([
        words(n, Math.min(...xs), Math.min(...ys), Math.max(...xs), Math.max(...ys)),
        words(...Array.from({length:n}, (_,i) => 4*i+3), 0),
        Buffer.alloc(points.length, 1), deltas(xs), deltas(ys)
    ]));
    metrics.push(words(576, Math.min(...xs)));
    offsets.push(long(length));
    length += data.length;
    return data;
}
tables.glyf = join(['1f 11 11 11 11 11 1f', ...chars.map(c => patterns[c])].map(glyph));
tables.hmtx = join(metrics);
tables.loca = join([...offsets, long(length)]);
const count = metrics.length;
words(count).copy(tables.maxp, 4);
words(48, 0, 528, 672).copy(tables.head, 36);
long(0).copy(tables.head, 8);
// Pixelify Sans ascent/descent at 1024 units per em.
words(942, -287, 0, 576, 48, 48, 528).copy(tables.hhea, 4);
words(count).copy(tables.hhea, 34);
const os = tables['OS/2'];
words(576).copy(os, 2);
join([long(3),long(1 << 6),long(0),long(0)]).copy(os, 42);
words(37, 0x2212, 942, -287, 0, 942, 287).copy(os, 64);

// Format 4, one segment per character followed by the sentinel.
const codes = [...chars.map(c => c.charCodeAt(0)), 65535];
const power = Math.floor(Math.log2(count));
tables.cmap = join([words(0,1,3,1), long(12),
    words(4,16+8*count,0,2*count,2 << power,power,2*count-(2 << power)),
    words(...codes,0,...codes,...chars.map((_,i) => i+1-codes[i]),1), Buffer.alloc(count*2)]);
const names = ['Manor Digits','Regular','ManorDigits 1.0','Manor Digits','Version 1.0','ManorDigits'];
const strings = names.map(s => Buffer.from(s,'utf16le').swap16());
let position = 0;
const records = strings.map((s,i) => {
    const record = words(3,1,0x409,i+1,s.length,position);
    position += s.length;
    return record;
});
tables.name = join([words(0,records.length,6+12*records.length), ...records, ...strings]);

function checksum(b) {
    let sum = 0;
    for (let i=0; i<b.length; i+=4) sum += b.readUInt32BE(i);
    return sum >>> 0;
}
const tags = Object.keys(tables).sort();
let offset = 12 + tags.length * 16;
let head;
const directory = tags.map(tag => {
    const data = tables[tag];
    if (tag === 'head') head = offset;
    const entry = join([Buffer.from(tag), long(checksum(pad(data))), long(offset), long(data.length)]);
    offset += pad(data).length;
    return entry;
});
const font = join([template.subarray(0,12), ...directory, ...tags.map(t => pad(tables[t]))]);
long(0xb1b0afba - checksum(font)).copy(font, head+8);
writeFileSync(new URL('ManorDigits.ttf', folder), font);
