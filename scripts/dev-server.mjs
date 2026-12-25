import http from "node:http";
import fs from "node:fs";
import path from "node:path";
import os from "node:os";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT_DIR = path.resolve(__dirname, "..");
const BUILDS_DIR = path.join(ROOT_DIR, "Builds");
const PORT = Number(process.env.PORT || 8080);
const HOST = "0.0.0.0";

const MIME_TYPES = {
  ".html": "text/html; charset=utf-8",
  ".js": "application/javascript; charset=utf-8",
  ".mjs": "application/javascript; charset=utf-8",
  ".css": "text/css; charset=utf-8",
  ".json": "application/json; charset=utf-8",
  ".webmanifest": "application/manifest+json; charset=utf-8",
  ".wasm": "application/wasm",
  ".data": "application/octet-stream",
  ".symbols": "application/octet-stream",
  ".png": "image/png",
  ".jpg": "image/jpeg",
  ".jpeg": "image/jpeg",
  ".webp": "image/webp",
  ".svg": "image/svg+xml",
  ".ico": "image/x-icon",
  ".wav": "audio/wav",
  ".mp3": "audio/mpeg",
  ".ogg": "audio/ogg",
  ".apk": "application/vnd.android.package-archive"
};

function getLanAddresses() {
  const nets = os.networkInterfaces();
  const addresses = [];
  for (const name of Object.keys(nets)) {
    for (const net of nets[name] || []) {
      if (net.family === "IPv4" && !net.internal) {
        addresses.push(net.address);
      }
    }
  }
  return addresses;
}

function getHeaders(filePath) {
  const headers = {
    "Cache-Control": "no-cache, no-store, must-revalidate"
  };

  let effectivePath = filePath;
  if (filePath.endsWith(".gz")) {
    headers["Content-Encoding"] = "gzip";
    effectivePath = filePath.slice(0, -3);
  } else if (filePath.endsWith(".br")) {
    headers["Content-Encoding"] = "br";
    effectivePath = filePath.slice(0, -3);
  }

  const ext = path.extname(effectivePath).toLowerCase();
  headers["Content-Type"] = MIME_TYPES[ext] || "application/octet-stream";
  return headers;
}

const server = http.createServer((req, res) => {
  try {
    const reqUrl = new URL(req.url || "/", `http://${req.headers.host || "localhost"}`);
    const decodedPath = decodeURIComponent(reqUrl.pathname);

    let safeRelPath = decodedPath.replace(/^\/+/, "");
    if (!safeRelPath || safeRelPath.endsWith("/")) {
      safeRelPath = path.join(safeRelPath, "index.html");
    }

    const absPath = path.resolve(BUILDS_DIR, safeRelPath);
    if (!absPath.startsWith(BUILDS_DIR)) {
      res.writeHead(403, { "Content-Type": "text/plain; charset=utf-8" });
      res.end("Forbidden");
      return;
    }

    let finalPath = absPath;
    if (fs.existsSync(finalPath) && fs.statSync(finalPath).isDirectory()) {
      finalPath = path.join(finalPath, "index.html");
    }

    if (!fs.existsSync(finalPath) || !fs.statSync(finalPath).isFile()) {
      res.writeHead(404, { "Content-Type": "text/plain; charset=utf-8" });
      res.end("Not Found: " + decodedPath);
      return;
    }

    const stat = fs.statSync(finalPath);
    const headers = getHeaders(finalPath);
    headers["Content-Length"] = stat.size;
    res.writeHead(200, headers);
    fs.createReadStream(finalPath).pipe(res);
  } catch (err) {
    res.writeHead(500, { "Content-Type": "text/plain; charset=utf-8" });
    res.end("Internal Server Error: " + err.message);
  }
});

if (!fs.existsSync(BUILDS_DIR)) {
  fs.mkdirSync(BUILDS_DIR, { recursive: true });
}

server.listen(PORT, HOST, () => {
  const lanIps = getLanAddresses();
  console.log("");
  console.log("  CasualStudioGame — Serveur de preview WebGL");
  console.log("  Dossier servi : " + BUILDS_DIR);
  console.log("  Local         : http://localhost:" + PORT + "/");
  if (lanIps.length > 0) {
    for (const ip of lanIps) {
      console.log("  Téléphone LAN : http://" + ip + ":" + PORT + "/");
    }
  } else {
    console.log("  Téléphone LAN : (aucune IP réseau local détectée)");
  }
  console.log("");
});
