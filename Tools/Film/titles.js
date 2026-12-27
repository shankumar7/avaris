// Draws moving titles as pictures: node titles.js JOBS.json OUT, with playwright. Called by cut.py.
// A job is {name, kind, words, frames, rate, beat}; its pictures become OUT/NAME/00000.png (or .jpg).
const { chromium } = require('playwright'), fs = require('fs'), path = require('path');
(async () => {
  const jobs = JSON.parse(fs.readFileSync(process.argv[2])), out = process.argv[3], only = process.argv[4] && process.argv[4].split(',').map(Number);
  const work = [];
  for (const job of jobs) {
    fs.mkdirSync(path.join(out, job.name), { recursive: true });
    for (let i = 0; i < job.frames; i++) if (!only || only.includes(i)) work.push([job, i]);
  }
  const browser = await chromium.launch();
  await Promise.all([0, 1, 2, 3].map(async () => {
    const page = await browser.newPage();
    await page.goto('file://' + path.join(__dirname, 'titles.html'));
    await page.evaluate(() => window.ready);
    for (let next; (next = work.shift());) {
      const [job, i] = next;
      const url = await page.evaluate(a => window.draw(...a), [job.kind, job.words, i / job.rate, job.frames / job.rate, job.beat]);
      fs.writeFileSync(path.join(out, job.name, String(i).padStart(5, '0') + (url.startsWith('data:image/png') ? '.png' : '.jpg')), Buffer.from(url.split(',')[1], 'base64'));
    }
  }));
  await browser.close();
})().catch(e => { console.error(e); process.exit(1); });
