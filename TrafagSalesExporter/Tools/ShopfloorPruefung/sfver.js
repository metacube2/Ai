// Setzt die Cache-Version in wwwroot/shopfloor/index.html (erste 8 Zeichen SHA256 von app.js + style.css ohne CR)
const fs = require("fs"), path = require("path"), crypto = require("crypto");
const dir = process.argv[2];
const b = Buffer.concat([fs.readFileSync(path.join(dir, "app.js")), fs.readFileSync(path.join(dir, "style.css"))]).filter(x => x !== 13);
const v = crypto.createHash("sha256").update(Buffer.from(b)).digest("hex").slice(0, 8);
const f = path.join(dir, "index.html");
const html = fs.readFileSync(f, "utf8").replace(/(app\.js\?v=)[0-9a-f]+/, "$1" + v).replace(/(style\.css\?v=)[0-9a-f]+/, "$1" + v);
fs.writeFileSync(f, html); console.log("v=" + v);
