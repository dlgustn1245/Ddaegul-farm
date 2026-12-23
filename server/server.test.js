import assert from 'node:assert/strict';
import { mkdtemp, readdir, writeFile } from 'node:fs/promises';
import { once } from 'node:events';
import { tmpdir } from 'node:os';
import path from 'node:path';
import test, { after } from 'node:test';

const dir = await mkdtemp(path.join(tmpdir(), 'ddaegul-'));
Object.assign(process.env, { DATA_DIR: dir, ADMIN_KEY: 'test-key', HOST: '127.0.0.1' });

// 서버가 보는 것은 PNG 머리 부분뿐이라 나머지는 0으로 채운다.
function png(width, height, bytes = 64) {
  const data = Buffer.alloc(bytes);
  Buffer.from('89504e470d0a1a0a0000000d49484452', 'hex').copy(data);
  data.writeUInt32BE(width, 16);
  data.writeUInt32BE(height, 20);
  return data;
}

// 중간에 실패해도 서버가 남아 테스트가 끝나지 않는 일이 없게
const servers = [];
after(() => servers.forEach((server) => { server.close(); server.closeAllConnections(); }));

async function start(tag) {
  // PORT=0 으로 두면 fetch 가 막는 포트(5060, 6000 등)가 걸릴 수 있다. 막힌 포트는 모두 10080 이하다.
  process.env.PORT = 20000 + Math.floor(Math.random() * 20000);
  const { server } = await import(`./server.js?${tag}`);
  servers.push(server);
  if (!server.listening) await once(server, 'listening');
  const base = `http://127.0.0.1:${server.address().port}`;
  return {
    server,
    get: (url) => fetch(base + url),
    list: async () => (await (await fetch(`${base}/drawings`)).json()).items,
    post: (crop, body) => fetch(`${base}/drawings?crop=${crop}`, { method: 'POST', body }),
    remove: (id, key) => fetch(`${base}/drawings/${id}`, { method: 'DELETE', headers: key ? { 'x-admin-key': key } : {} }),
  };
}

test('그림 받기부터 퇴장, 삭제, 복원까지', async () => {
  for (let id = 1; id <= 30; id++) await writeFile(path.join(dir, `${id}-potato.png`), png(725, 600));
  await writeFile(path.join(dir, '31-potato.png.tmp'), 'half written');
  const a = await start('a');

  assert.equal((await a.get('/')).status, 200);
  assert.deepEqual((await a.list()).map((item) => item.id), Array.from({ length: 30 }, (_, i) => i + 1), '저장된 그림 복원');

  // 잘못된 그림은 거절
  assert.equal((await a.post('onion', png(725, 600))).status, 400);
  assert.equal((await a.post('toString', png(725, 600))).status, 400);
  assert.equal((await a.post('potato', 'hello')).status, 400);
  assert.equal((await a.post('potato', png(30000, 30000))).status, 400);
  assert.equal((await a.post('potato', png(1160, 490))).status, 400, '고구마 크기는 감자가 아님');
  assert.equal((await a.post('potato', png(725, 600, 301 * 1024))).status, 413);
  assert.equal((await a.list()).length, 30);

  // 31번째가 오면 가장 오래된 것이 퇴장하고 old/ 에 남는다
  const sent = png(1160, 490, 5000);
  const created = await a.post('sweetpotato', sent);
  assert.equal(created.status, 201);
  const { id } = await created.json();
  const items = await a.list();
  assert.equal(items.length, 30);
  assert.equal(items[0].id, 2);
  assert.deepEqual(items.at(-1), { id, crop: 'sweetpotato' });
  assert.deepEqual(await readdir(path.join(dir, 'old')), ['1-potato.png']);

  const image = await a.get(`/drawings/${id}.png`);
  assert.equal(image.headers.get('content-type'), 'image/png');
  assert.deepEqual(Buffer.from(await image.arrayBuffer()), sent);

  // 삭제는 비밀키가 있어야 한다
  assert.equal((await a.remove(2)).status, 403);
  assert.equal((await a.remove(2, 'wrong')).status, 403);
  assert.equal((await a.remove(2, 'test-key')).status, 204);
  assert.equal((await a.remove(2, 'test-key')).status, 404);
  assert.equal((await a.get('/drawings/2.png')).status, 404);
  assert.equal((await a.get('/..%2f.env')).status, 404);

  // 당근도 받는다. 아래 다시 켜기에서 파일 이름으로 복원되는 것까지 확인한다
  assert.equal((await a.post('carrot', png(725, 600))).status, 400, '감자 크기는 당근이 아님');
  assert.equal((await a.post('carrot', png(600, 850))).status, 201);

  // 동시에 보내도 id가 겹치지 않고, 1분에 30장까지만 받는다
  const burst = await Promise.all(Array.from({ length: 32 }, () => a.post('potato', png(725, 600))));
  assert.equal(burst.filter((res) => res.status === 201).length, 28);
  assert.equal(burst.filter((res) => res.status === 429).length, 4);
  const before = await a.list();
  assert.equal(new Set(before.map((item) => item.id)).size, 30);
  assert.equal(before.filter((item) => item.crop === 'carrot').length, 1);

  // 다시 켜도 그대로
  a.server.close();
  const b = await start('b');
  assert.deepEqual(await b.list(), before.toSorted((x, y) => x.id - y.id));
  b.server.close();
});
