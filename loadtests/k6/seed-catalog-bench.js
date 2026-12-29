// Yük testi için sentetik ürün verisi (~20 bin). Yerel docker compose Mongo'sunda çalışır:
//   docker compose exec -T mongodb mongosh CatalogDb --quiet < loadtests/k6/seed-catalog-bench.js
// Belgeler Description'da "[bench]" etiketi taşır; temizlemek için:
//   db.Products.deleteMany({ Description: /^\[bench\]/ })
// SearchText, ProductSearchFields.Normalize ile aynı biçimde (küçük harf, Türkçe harfler ASCII'ye) üretilir.

const words = ['masa', 'sandalye', 'lamba', 'çanta', 'ayna', 'kupa', 'tencere', 'yastık', 'halı', 'vazo',
  'saat', 'defter', 'kalem', 'abajur', 'şemsiye', 'bardak', 'tabak', 'kilim', 'raf', 'dolap'];
const adjectives = ['ahşap', 'metal', 'seramik', 'deri', 'işıklı', 'katlanır', 'minimal', 'klasik', 'modern', 'rustik'];
const categories = ['Ev', 'Mutfak', 'Banyo', 'Aydınlatma', 'Ofis', 'Dekorasyon', 'Bahçe', 'Tekstil'];

function normalize(text) {
  return text.toLocaleLowerCase('tr-TR')
    .replace(/ı/g, 'i').replace(/ğ/g, 'g').replace(/ü/g, 'u')
    .replace(/ş/g, 's').replace(/ö/g, 'o').replace(/ç/g, 'c');
}

const pick = (arr) => arr[Math.floor(Math.random() * arr.length)];
const docs = [];
for (let i = 0; i < 20000; i++) {
  const name = `${pick(adjectives)} ${pick(words)} ${i}`;
  const category = pick(categories);
  const description = `[bench] ${pick(adjectives)} ${pick(words)} ${pick(words)} ürünü`;
  const price = 50 + Math.floor(Math.random() * 2000);
  const compareAt = Math.random() < 0.3 ? price + Math.floor(Math.random() * 500) : null;
  const compare = compareAt && compareAt > price ? compareAt : null;
  docs.push({
    Name: name,
    Description: description,
    Price: price,
    ImageUrl: `/img/bench/${i}.jpg`,
    Category: category,
    Material: '',
    Dimensions: '',
    Color: '',
    SpinFrames: [],
    CompareAtPrice: compare,
    IsSample: false,
    SearchText: normalize(`${name} ${category} ${description}`),
    DiscountPercent: compare ? Math.round((1 - price / compare) * 100) : 0,
  });
}
const result = db.getSiblingDB('CatalogDb').Products.insertMany(docs);
print(`inserted=${Object.keys(result.insertedIds).length}`);
