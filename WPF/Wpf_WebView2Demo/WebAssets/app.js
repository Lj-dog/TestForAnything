// 该文件通过 <script type="module"> 加载，用于验证 SetVirtualHostNameToFolderMapping
// 能完美解决 file:// 协议下 ES Module 报 CORS 错误的问题。
const output = document.getElementById('apiOutput');
const esmStatus = document.getElementById('esmStatus');
if (esmStatus) {
  esmStatus.textContent = `ES Module 加载成功（当前源：${window.location.origin}）`;
}

document.getElementById('btnFetchApi')?.addEventListener('click', async () => {
  output.textContent = '正在请求 https://appassets.example/api/system-info ...';
  try {
    const resp = await fetch('/api/system-info', {
      headers: { 'X-From-Frontend': 'SpaModule' }
    });
    const text = await resp.text();
    output.textContent = `HTTP ${resp.status} ${resp.statusText}\nX-Handled-By: ${resp.headers.get('X-Handled-By')}\n\n${text}`;
  } catch (err) {
    output.textContent = `请求失败: ${err}`;
  }
});

document.getElementById('btnFetchBlocked')?.addEventListener('click', async () => {
  output.textContent = '正在请求 https://appassets.example/blocked/secret.json ...';
  try {
    const resp = await fetch('/blocked/secret.json');
    const text = await resp.text();
    output.textContent = `HTTP ${resp.status} ${resp.statusText}\n${text}`;
  } catch (err) {
    output.textContent = `已被拦截或请求失败: ${err}`;
  }
});
