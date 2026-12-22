async function test() {
  const res = await fetch('https://online-fix.me/games/', {
    headers: { 'User-Agent': 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36' }
  });
  const buf = await res.arrayBuffer();
  let html = new TextDecoder('windows-1251').decode(buf);
  const articles = [...html.matchAll(/<article class="news">([\s\S]*?)<\/article>/gi)];
  console.log('Total articles:', articles.length);
  for (let i = 0; i < 5; i++) {
    const art = articles[i][1];
    const linkMatch = art.match(/href="(https:\/\/online-fix\.me\/games\/[^"]+)"/);
    const imgMatch = art.match(/(?:data-src|src)="(https:\/\/online-fix\.me\/uploads\/[^"]+)"/);
    const titleMatch = art.match(/alt="([^"]+)"/) || art.match(/<h\d[^>]*>([^<]+)<\/h\d>/);
    console.log({
      title: titleMatch ? titleMatch[1] : null,
      link: linkMatch ? linkMatch[1] : null,
      img: imgMatch ? imgMatch[1] : null
    });
  }
}
test();
