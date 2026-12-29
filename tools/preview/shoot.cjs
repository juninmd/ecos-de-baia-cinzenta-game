// Tira fotos das plantas: node tools/preview/shoot.cjs <planta> <pasta> [nome da vista] [--flat]
// Precisa de `npm install` nesta pasta, do Playwright com Chromium e do .NET 8.
const http = require('http'), fs = require('fs'), path = require('path');
const { execFileSync } = require('child_process');
const { chromium } = require('playwright');
const root = path.resolve(__dirname, '../..');
const args = process.argv.slice(2).filter(a => !a.startsWith('--'));
const flat = process.argv.includes('--flat');
const [level = 'cap01', out = path.join(__dirname, 'out'), only] = args;
const views = JSON.parse(fs.readFileSync(path.join(__dirname, 'views.json'), 'utf8'))[level];
const tmp = path.join(__dirname, 'out');
fs.mkdirSync(out, { recursive: true });
execFileSync('dotnet', ['run', '--project', path.join(__dirname, 'export'), '--', tmp], { stdio: 'inherit' });
const types = { '.html': 'text/html', '.js': 'text/javascript', '.json': 'application/json', '.gltf': 'application/json', '.jpg': 'image/jpeg', '.png': 'image/png' };
const server = http.createServer((req, res) => {
  const file = path.join(root, decodeURIComponent(new URL(req.url, 'http://x').pathname));
  if (!file.startsWith(root + path.sep) || !fs.existsSync(file) || fs.statSync(file).isDirectory()) { res.writeHead(404); return res.end(); }
  res.writeHead(200, { 'content-type': types[path.extname(file)] ?? 'application/octet-stream' });
  fs.createReadStream(file).pipe(res);
}).listen(0, '127.0.0.1', async () => {
  const base = `http://127.0.0.1:${server.address().port}`;
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
  let bad = false;
  await Promise.all(views.filter(v => !only || v.name === only).map(async v => {
    const page = await browser.newPage({ viewport: { width: 1280, height: 720 } });
    page.on('pageerror', e => { bad = true; console.error(v.name, e.message); });
    const u = new URL('/tools/preview/view.html', base);
    u.searchParams.set('json', `/tools/preview/out/${level}.json`);
    for (const k of ['eye', 'look', 'fov', 'man']) if (v[k]) u.searchParams.set(k, v[k]);
    if (flat) u.searchParams.set('flat', '1');
    await page.goto(u.href);
    await page.waitForFunction(() => window.preview, null, { timeout: 150000 });
    const info = await page.evaluate(() => ({ p: [...new Set(window.preview.problems)], t: window.preview.triangles, c: window.preview.calls }));
    if (info.p.length) { bad = true; console.error(info.p.join('\n')); }
    await page.screenshot({ path: path.join(out, `${level}_${v.name}.png`) });
    console.log(`${v.name}: ${info.t} triângulos, ${info.c} desenhos`);
    await page.close();
  }));
  await browser.close();
  server.close();
  process.exitCode = bad ? 1 : 0;
});
