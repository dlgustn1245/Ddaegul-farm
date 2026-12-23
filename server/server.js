// 데굴데굴 감자밭 서버. 외부 패키지 없음.
//
//   GET    /                        모바일 페이지
//   POST   /drawings?crop=potato    본문 = PNG  → 201 {"id":…}
//   GET    /drawings                지금 화면에 있어야 할 작물, 오래된 순 → {"items":[{"id":…,"crop":"potato"}]}
//   GET    /drawings/<id>.png       작물 그림 (투명 배경, 테두리 포함)
//   DELETE /drawings/<id>           x-admin-key 헤더 필요 → 204
//
// 유니티는 GET /drawings 를 주기적으로 불러 화면과 비교한다. 새로 생긴 id는 등장, 없어진 id는 퇴장.
import http from 'node:http';
import { createHash, timingSafeEqual } from 'node:crypto';
import { mkdir, readdir, readFile, rename, unlink, writeFile } from 'node:fs/promises';
import { networkInterfaces } from 'node:os';
import path from 'node:path';

const HERE = import.meta.dirname;
const DATA = process.env.DATA_DIR || path.join(HERE, 'data');
const OLD = path.join(DATA, 'old');
const ADMIN_KEY = process.env.ADMIN_KEY || '';
const ON_SCREEN = 30;
const PER_MINUTE = 30;
const MAX_BYTES = 300 * 1024;
// public/index.html 의 VIEW × SCALE 과 같아야 한다.
const SIZE = { potato: [725, 600], sweetpotato: [1160, 490], carrot: [600, 850] };

await mkdir(OLD, { recursive: true });
const items = (await readdir(DATA))
  .map((name) => /^(\d+)-(\w+)\.png$/.exec(name))
  .filter((match) => match && Object.hasOwn(SIZE, match[2]))
  .map(([, id, crop]) => ({ id: Number(id), crop }))
  .sort((a, b) => a.id - b.id);
let lastId = items.at(-1)?.id ?? 0;
let accepted = [];
await retireOldest();

function fileOf({ id, crop }) {
  return `${id}-${crop}.png`;
}

// ponytail: 퇴장한 그림은 지우지 않고 old/ 에 쌓아 둔다. 장당 수십 KB라 디스크가 걱정될 만큼 쌓이면 정리 작업을 추가.
async function retireOldest() {
  while (items.length > ON_SCREEN) {
    const name = fileOf(items.shift());
    await rename(path.join(DATA, name), path.join(OLD, name));
  }
}

// 크기까지 확인하는 이유: 작은 파일이 거대한 해상도를 선언하면 유니티가 디코딩하다 메모리를 다 쓴다.
function isDrawing(png, [width, height]) {
  return png.length > 33
    && png.subarray(0, 8).equals(Buffer.from('89504e470d0a1a0a', 'hex'))
    && png.toString('latin1', 12, 16) === 'IHDR'
    && png.readUInt32BE(16) === width
    && png.readUInt32BE(20) === height;
}

async function readBody(req) {
  if (Number(req.headers['content-length']) > MAX_BYTES) return null;
  const chunks = [];
  let size = 0;
  for await (const chunk of req) {
    size += chunk.length;
    if (size > MAX_BYTES) return null;
    chunks.push(chunk);
  }
  return Buffer.concat(chunks);
}

function isAdmin(req) {
  const hash = (text) => createHash('sha256').update(text).digest();
  return ADMIN_KEY !== '' && timingSafeEqual(hash(String(req.headers['x-admin-key'])), hash(ADMIN_KEY));
}

// ponytail: 전체 합산 제한. 전시장 와이파이·통신사망은 여러 명이 IP 하나를 같이 써서 IP별 제한은 정상 관람객을 막는다.
function underLimit() {
  const now = Date.now();
  accepted = accepted.filter((time) => time > now - 60_000);
  return accepted.length < PER_MINUTE && accepted.push(now);
}

async function handle(req, res) {
  const url = new URL(req.url, 'http://localhost');
  const route = `${req.method} ${url.pathname}`;
  const send = (status, body = '', type = 'application/json', headers = {}) =>
    res.writeHead(status, { 'content-type': type, 'x-content-type-options': 'nosniff', 'cache-control': 'no-store', ...headers }).end(body);
  const fail = (status, error) => send(status, JSON.stringify({ error }));

  if (route === 'GET /') {
    return send(200, await readFile(path.join(HERE, 'public/index.html')), 'text/html; charset=utf-8');
  }

  if (route === 'GET /drawings') return send(200, JSON.stringify({ items }));

  if (route === 'POST /drawings') {
    const crop = url.searchParams.get('crop');
    if (!Object.hasOwn(SIZE, crop)) return fail(400, 'unknown crop');
    const png = await readBody(req);
    if (!png) return send(413, '{"error":"too large"}', undefined, { connection: 'close' });
    if (!isDrawing(png, SIZE[crop])) return fail(400, 'not a drawing');
    if (!underLimit()) return fail(429, 'too many drawings');

    const item = { id: lastId = Math.max(Date.now(), lastId + 1), crop };
    const file = path.join(DATA, fileOf(item));
    await writeFile(`${file}.tmp`, png); // 쓰다가 꺼져도 깨진 그림이 복원되지 않게
    await rename(`${file}.tmp`, file);
    items.push(item);
    await retireOldest();
    return send(201, JSON.stringify({ id: item.id }));
  }

  const [, id, ext] = /^\/drawings\/(\d+)(\.png)?$/.exec(url.pathname) ?? [];
  const index = items.findIndex((item) => item.id === Number(id));

  if (req.method === 'GET' && ext && index >= 0) {
    return send(200, await readFile(path.join(DATA, fileOf(items[index]))), 'image/png', { 'cache-control': 'public, max-age=31536000, immutable' });
  }

  if (req.method === 'DELETE' && id && !ext) {
    if (!isAdmin(req)) return fail(403, 'wrong admin key');
    if (index < 0) return fail(404, 'not found');
    const [item] = items.splice(index, 1);
    await unlink(path.join(DATA, fileOf(item)));
    return send(204);
  }

  return fail(404, 'not found');
}

export const server = http.createServer((req, res) => {
  handle(req, res).catch((error) => {
    console.error(req.method, req.url, error);
    if (!res.headersSent) res.writeHead(500).end();
  });
});

server.listen(process.env.PORT ?? 3000, process.env.HOST, () => {
  const { port } = server.address();
  console.log(`이 PC:   http://localhost:${port}`);
  for (const { address, family, internal } of Object.values(networkInterfaces()).flat()) {
    if (family === 'IPv4' && !internal) console.log(`폰에서:  http://${address}:${port}  (같은 공유기)`);
  }
  if (!ADMIN_KEY) console.warn('ADMIN_KEY가 없어 그림 삭제가 꺼져 있습니다.');
});
