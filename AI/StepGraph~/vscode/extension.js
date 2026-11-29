// Step graph in a VS Code panel. Runs ../gen.js on the open repo (git only, no network); the panel gets no network, no files
const vscode = require("vscode"), cp = require("child_process"), path = require("path"), crypto = require("crypto");
const GEN = path.join(__dirname, "..", "gen.js");

function run(cmd, args, cwd, env){ return new Promise((ok, no) => cp.execFile(cmd, args, {cwd, env:{...process.env, ...env}, maxBuffer:1 << 28}, (e, out, err) => e ? no(new Error(err || e.message)) : ok(out))); }
const root = () => vscode.workspace.workspaceFolders?.[0]?.uri.fsPath;

async function pickRef(cwd, title){ // branches first, then the last 30 commits
  const refs = (await run("git", ["for-each-ref", "--format=%(refname:short)", "refs/heads", "refs/remotes"], cwd)).split("\n").filter(Boolean).map(r => ({label:r, description:"branch"}));
  const log = (await run("git", ["log", "-30", "--format=%h\t%s"], cwd)).split("\n").filter(Boolean).map(l => { const [h, s] = l.split("\t"); return {label:h, description:s}; });
  const p = await vscode.window.showQuickPick([{label:"WORK", description:"files on disk, not committed"}, ...refs, ...log], {title, matchOnDescription:true});
  return p?.label;
}

async function show(context, a, b){
  const cwd = root(); if(!cwd) return vscode.window.showErrorMessage("Step graph: open the game's folder first.");
  let html;
  try{ html = await vscode.window.withProgress({location:vscode.ProgressLocation.Notification, title:`Step graph ${a} → ${b}`},
    () => run(process.execPath, [GEN, a, b], cwd, {ELECTRON_RUN_AS_NODE:"1", STEPGRAPH_ONE:"1"})); } // VS Code's own Node: nothing to install
  catch(e){ return vscode.window.showErrorMessage("Step graph: " + e.message.slice(0, 300)); }
  const panel = vscode.window.createWebviewPanel("stepGraph", `Step graph ${a} → ${b}`, vscode.ViewColumn.Active,
    {enableScripts:true, localResourceRoots:[], retainContextWhenHidden:true}); // no local files
  const nonce = crypto.randomBytes(16).toString("base64"), store = context.workspaceState.get("stepGraph.store", {});
  const csp = `default-src 'none'; script-src 'nonce-${nonce}'; style-src 'unsafe-inline'; img-src data:; font-src data:; frame-src 'self' data:;`; // no network at all
  panel.webview.html = `<!doctype html><html><head><meta charset="utf-8"><meta http-equiv="Content-Security-Policy" content="${csp}"><meta name="viewport" content="width=device-width,initial-scale=1">`
    + `<script nonce="${nonce}">window.STEPGRAPH_STORE = ${JSON.stringify(store).replace(/</g, "\\u003c")};</script></head><body>`
    + html.replace(/<link[^>]*fonts\.googleapis[^>]*>/g, "").replace(/<script>/g, `<script nonce="${nonce}">`) + `</body></html>`; // no web fonts: no network
  panel.webview.onDidReceiveMessage(async m => {
    if(m?.type === "store" && typeof m.id === "string" && m.id.startsWith("review/")){ store[m.id] = m.data; await context.workspaceState.update("stepGraph.store", store); } // accepted changes and seen views
    if(m?.type === "open" && typeof m.file === "string"){ // the function's file, at its line; only files inside the repo
      const file = path.resolve(cwd, m.file); if(!file.startsWith(cwd + path.sep)) return;
      const doc = await vscode.workspace.openTextDocument(file), line = Math.max(0, (m.line | 0) - 1);
      vscode.window.showTextDocument(doc, {viewColumn:vscode.ViewColumn.Beside, selection:new vscode.Range(line, 0, line, 0)});
    }
  });
}

exports.activate = context => {
  context.subscriptions.push(
    vscode.commands.registerCommand("stepGraph.compare", async () => { const cwd = root(); if(!cwd) return;
      const b = await pickRef(cwd, "Compare: new"); if(!b) return; const a = await pickRef(cwd, `Compare ${b} with: old`); if(a) show(context, a, b); }),
    vscode.commands.registerCommand("stepGraph.last", () => show(context, "HEAD~1", "HEAD")));
};
exports.deactivate = () => {};
