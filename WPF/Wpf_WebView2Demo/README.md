# WPF WebView2 综合示例项目（经典用法 & 避坑实战指南）

基于 `.NET 8` + `WPF` + `Microsoft.Web.WebView2` 构建的交互式演示项目，内嵌离线 `WebAssets` 前端资源，无需外网即可运行体验 **6 大经典使用方式** 与 **6 大高频工程坑及其主流解决方案**。

---

## 目录

- [运行环境与启动](#运行环境与启动)
- [功能总览](#功能总览)
- [一、经典使用方式逐页实战](#一经典使用方式逐页实战)
  - [1. 基础导航与安全配置](#1-基础导航与安全配置)
  - [2. JS ↔ C# 双向通信](#2-js--c-双向通信)
  - [3. 虚拟主机与请求拦截](#3-虚拟主机与请求拦截)
  - [4. 新窗口、下载与导出 PDF](#4-新窗口下载与导出-pdf)
  - [5. MVVM 解耦封装模式](#5-mvvm-解耦封装模式)
  - [6. Cookie/SSO 与多 Profile](#6-cookiesso-与多-profile)
- [二、经典坑复现与解法逐页实战](#二经典坑复现与解法逐页实战)
  - [坑 1：WPF 空域问题（Airspace）](#坑-1wpf-空域问题airspace)
  - [坑 2：UserDataFolder 权限与初始化竞态](#坑-2userdatafolder-权限与初始化竞态)
  - [坑 3：TabControl 切换重置与进程泄漏](#坑-3tabcontrol-切换重置与进程泄漏)
  - [坑 4：暗色白屏、UI 线程死锁与快捷键被吞](#坑-4暗色白屏ui-线程死锁与快捷键被吞)
  - [坑 5：Runtime 缺失与渲染进程崩溃死白](#坑-5runtime-缺失与渲染进程崩溃死白)
  - [坑 6：文件拖拽覆盖页面与真实路径获取](#坑-6文件拖拽覆盖页面与真实路径获取)
- [三、跨框架（.NET 8 / .NET Framework 4.7.2 / .NET Standard 2.0）说明](#三跨框架net-8--net-framework-472--net-standard-20说明)

---

## 运行环境与启动

- **系统**：Windows 10 1809+（Build 17763+）或 Windows 11
- **SDK / 运行时**：.NET 8 Desktop Runtime / SDK、Microsoft Edge WebView2 Runtime（Evergreen）

```powershell
cd WebView2Demo
dotnet build .\WebView2Demo.sln
dotnet run --project .\Demo\Demo.csproj
```

主窗口左下角状态栏会实时显示 **WebView2 Runtime 版本** 与当前后台运行的 **`msedgewebview2` 进程数**。

---

## 功能总览

### 经典使用方式

| 模块 | 核心 API | 典型使用场景 |
| --- | --- | --- |
| **1. 基础导航与安全配置** | `CoreWebView2Environment.CreateAsync`、`EnsureCoreWebView2Async`、`CoreWebView2.Settings`、`NavigateToString` | 内嵌文档、报表预览、企业门户，裁剪右键菜单/F12/缩放 |
| **2. JS ↔ C# 双向通信** | `ExecuteScriptAsync`、`PostWebMessageAsJson` + `WebMessageReceived`、`AddHostObjectToScript` | Hybrid 混合应用（WPF 提供本地/硬件能力，前端负责交互） |
| **3. 虚拟主机与请求拦截** | `SetVirtualHostNameToFolderMapping`、`AddWebResourceRequestedFilter`、`WebResourceRequested` | 离线 Vue/React SPA、无端口虚拟 API、统一注入认证 Header |
| **4. 新窗口、下载与导出 PDF** | `NewWindowRequested` + `GetDeferral()`、`DownloadStarting`、`CapturePreviewAsync`、`PrintToPdfAsync` | 接管 `target="_blank"` / `window.open`、静默下载、截图与 PDF 导出 |
| **5. MVVM 解耦封装模式** | Attached Behavior（`WebView2MvvmBehavior`）+ `WebViewBridgeProxy` + `ICommand` | 企业级 MVVM，ViewModel 零 UI 引用、可放 `.NET Standard 2.0` |
| **6. Cookie/SSO 与多 Profile** | `CoreWebView2.CookieManager`、`CoreWebView2ControllerOptions.ProfileName`、`IsInPrivateModeEnabled` | 客户端与网页单点登录 Cookie 同步、同进程多账号互不串号 |

### 经典坑与解决方案

| 经典坑 | 根因 | 最佳 / 常用解决方案 |
| --- | --- | --- |
| **坑 1：WPF 空域问题** | 标准 `WebView2` 基于 `HwndHost`，永远盖住同窗口 WPF 浮层、圆角与动画 | `WebView2CompositionControl`（现代首选）/ 跟随 `Popup`（低版本兼容）/ 截图占位（模态弹窗零依赖） |
| **坑 2：环境与初始化竞态** | 默认目录无写权限；同目录参数冲突报 `0x8007139F`；XAML 写 `Source` 竞态 | 显式指向 `%LocalAppData%`；`Lazy<Task<CoreWebView2Environment>>` 单例；代码先 `EnsureCoreWebView2Async` 再 `Navigate` |
| **坑 3：Tab 切换重置与泄漏** | `TabControl` 切换卸载旧视觉树导致重载丢状态；不 `Dispose()` 残留进程 | 保活容器用 `Visibility` 切换 + 后台 `TrySuspendAsync()` + 关闭时规范 `Dispose()` |
| **坑 4：白屏、死锁与快捷键** | 默认背景纯白；回调里写 `.Result` 死锁 UI 线程；焦点吞掉快捷键 | 设 `DefaultBackgroundColor`；`Dispatcher.InvokeAsync` 异步往返；`PreviewKeyDown` 置 `e.Handled = true` |
| **坑 5：Runtime 缺失与崩溃** | 精简系统未装 Runtime；渲染进程 OOM 后界面死白 | 启动前 `GetAvailableBrowserVersionString()` 自检；监听 `ProcessFailed` 自动重载或重建 |
| **坑 6：文件拖拽陷阱** | 拖入本地文件直接跳转覆盖业务页；JS `File` 拿不到真实本地路径 | 禁拖设 `AllowExternalDrop = false`；接文件用 `postMessageWithAdditionalObjects` + C# 读 `CoreWebView2File.Path` |

---

## 一、经典使用方式逐页实战

### 1. 基础导航与安全配置

**适用场景**：在桌面软件里内嵌帮助文档、内部系统页面，同时需要按产品需求禁用 F12 调试、默认右键菜单或缩放。

#### 怎么操作 & 会看到什么效果
1. **地址栏与历史栈**：在顶部地址栏可输入任意 URL 按回车或点「前往」。先点网页里的 **「跳转到站内子页 (?page=2)」**，顶部标签会变为 `[当前第 2 页]`，此时工具栏左上角 **`← 后退`** 按钮亮起；点后退再点 **`前进 →`**，页面与底部日志中的 `[NavigationCompleted]` 会同步更新。
2. **缩放**：拖动右上角「缩放」滑块（`50% ~ 200%`），网页内容实时放大或缩小。
3. **加载内存 HTML**：点击 **`加载离线 HTML`**，直接渲染一段内存中的 HTML 字符串，无需磁盘文件。
4. **5 项实时安全开关（`CoreWebView2.Settings`）**：
   - **显示左下角链接状态栏**：默认未勾选。把鼠标悬停在网页蓝色链接上观察，再勾选此项重新悬停，**浏览器左下角会浮出灰色目标网址预览条**。
   - **允许 DevTools (F12)**：取消勾选后按 `F12`，开发者工具无法打开。
   - **允许默认右键菜单**：取消勾选后在网页空白处右键，Edge 原生右键菜单不再弹出。
   - **允许 Ctrl+滚轮缩放**：取消勾选后按住 `Ctrl` 滚轮，页面不再缩放。
   - **允许浏览器内置快捷键**：取消勾选后，`Ctrl+F`（页内查找）、`Ctrl+P`（打印）、`F5`（刷新）均被屏蔽。
5. **动态标题事件**：点网页底部的「修改页面标题」，底部日志立即打印 `[DocumentTitleChanged]`。

#### 代码怎么写会怎样

```csharp
// ❌ 错误写法：在 XAML 里写 <wv2:WebView2 Source="https://..." />，随后又调用 EnsureCoreWebView2Async(customEnv)
// 后果：Source 会抢先触发默认环境初始化，导致后续传入自定义 Environment 时抛出 InvalidOperationException。

// ✅ 正确写法：不在 XAML 写 Source，代码中先传入共享 Environment 初始化，再设置 Settings 并 Navigate
var env = await WebView2EnvironmentManager.GetSharedEnvironmentAsync();
await Browser.EnsureCoreWebView2Async(env);
var s = Browser.CoreWebView2.Settings;
s.AreDevToolsEnabled = false;          // 生产环境禁用 F12
s.AreDefaultContextMenusEnabled = false; // 禁用原生右键菜单
s.IsStatusBarEnabled = false;          // 隐藏左下角链接预览条
Browser.CoreWebView2.Navigate(url);
```

- **对应源码**：[BasicNavigationView.xaml](WebView2Demo/Demo/Views/Classic/BasicNavigationView.xaml)、[BasicNavigationView.xaml.cs](WebView2Demo/Demo/Views/Classic/BasicNavigationView.xaml.cs)、[basic-nav.html](WebView2Demo/Demo/WebAssets/basic-nav.html)

---

### 2. JS ↔ C# 双向通信

**适用场景**：混合桌面应用（前端负责表单/图表/富文本，WPF 负责读写本地文件、串口硬件、数据库）。

#### 怎么操作 & 会看到什么效果
1. **方式 1（C# 主动调 JS 函数并拿返回值）**：点击顶部 **`方式1: ExecuteScriptAsync 调用 JS`**，页面日志框显示 `[被 ExecuteScriptAsync 调用]`，WPF 底部日志打印返回的 JSON（例如 `{"greeting":"Hi ...","doubled":42,...}`）。
2. **方式 2（异步消息总线，最推荐）**：
   - C# → JS：点击 **`方式2: PostWebMessageAsJson 推送`**，网页日志区立刻收到 `[收到 WPF WebMessage]`。
   - JS → C#：在网页第 1 块点 **`发送给 WPF`**，WPF 底部日志立刻打印 `[Web -> WPF WebMessageReceived]`。
3. **方式 3（JS 直接调用 C# 对象）**：在网页第 2 块依次点击 `调用 GetMachineSummary()`、`调用 AddNumbers(18, 24)`、`调用 SaveDraft()`，网页日志会直接拿到 C# 方法的返回值，WPF 日志同步记录被 JS 调用的明细。

#### 代码怎么写会怎样

```csharp
// ❌ 错误写法 1：HostBridgeObject 不加 [ComVisible(true)] 和 [ClassInterface(ClassInterfaceType.AutoDual)]
// 后果：JS 端 window.chrome.webview.hostObjects.desktopBridge 调用方法时报错或找不到成员。

// ❌ 错误写法 2：把 ExecuteScriptAsync("getTitle()") 返回的字符串直接当纯文本用
// 后果：ExecuteScriptAsync 永远返回 JSON 编码字符串（带双引号，如 "\"标题\""），需反序列化。

// ✅ 正确写法：HostObject 标齐特性 + WebMessage 优先用 JSON + ExecuteScript 结果反序列化
[ClassInterface(ClassInterfaceType.AutoDual)]
[ComVisible(true)]
public class HostBridgeObject { /* ... */ }

var rawJson = await core.ExecuteScriptAsync($"window.demoCalcFromWpf({JsonSerializer.Serialize(input)}, 21)");
core.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "wpf-notify", payload = text }));
```

- **对应源码**：[JsInteropView.xaml.cs](WebView2Demo/Demo/Views/Classic/JsInteropView.xaml.cs)、[HostBridgeObject.cs](WebView2Demo/Demo/Models/HostBridgeObject.cs)、[interop.html](WebView2Demo/Demo/WebAssets/interop.html)

---

### 3. 虚拟主机与请求拦截

**适用场景**：将打包好的 Vue/React 离线前端资源放进软件安装包，不启动本地 HTTP 端口即可正常使用 ES Module 与 `fetch`；同时由 C# 拦截特定路径提供本地 API 数据或拦截敏感请求。

#### 怎么操作 & 会看到什么效果
1. 打开页面即可看到绿色徽章 **`ES Module 加载成功（当前源：https://appassets.example）`**，证明离线 `<script type="module">` 已摆脱 `file://` 的 CORS 限制。
2. **模拟本地虚拟 API**：保持勾选「拦截 `/api/system-info`」，点击网页里的 **`请求虚拟 API (/api/system-info)`**，输出框会显示 `HTTP 200 OK`、`X-Handled-By: WPF-CSharp-Interceptor` 以及本机名、进程 ID、内存占用和注入的 `X-WPF-Client` Header。取消该勾选再点一次，则会落盘查找失败返回 404，直观对比拦截效果。
3. **策略拦截 403 vs 放行 200**：保持勾选「拦截 `/blocked/*`」，点击 **`请求受保护/拦截资源 (/blocked/secret.json)`**，返回 `HTTP 403 Forbidden`；**取消勾选该复选框后再点一次**，请求被放行，直接读出本地 `WebAssets/blocked/secret.json` 的真实 JSON 内容（`HTTP 200 OK`）。

#### 代码怎么写会怎样

```csharp
// ❌ 错误写法：直接用 file:///D:/app/index.html 加载前端项目，或 Filter 写成 "*" 拦截所有外网/静态资源
// 后果：file:// 下 ES Module 和 fetch 必报 CORS 跨域失败；全量拦截会拖慢所有图片/字体加载性能。

// ✅ 正确写法：本地目录映射为虚拟 HTTPS 域名 + 精确声明需要拦截的 URL 前缀
core.SetVirtualHostNameToFolderMapping(
    "appassets.example", assetsFolder, CoreWebView2HostResourceAccessKind.Allow);
core.AddWebResourceRequestedFilter("https://appassets.example/*", CoreWebView2WebResourceContext.All);
core.WebResourceRequested += (s, e) => {
    if (e.Request.Uri.Contains("/api/system-info"))
        e.Response = env.CreateWebResourceResponse(stream, 200, "OK", "Content-Type: application/json");
};
```

- **对应源码**：[VirtualHostAndInterceptView.xaml.cs](WebView2Demo/Demo/Views/Classic/VirtualHostAndInterceptView.xaml.cs)、[spa-app.html](WebView2Demo/Demo/WebAssets/spa-app.html)、[app.js](WebView2Demo/Demo/WebAssets/app.js)、[secret.json](WebView2Demo/Demo/WebAssets/blocked/secret.json)

---

### 4. 新窗口、下载与导出 PDF

**适用场景**：防止网页 `target="_blank"` 弹出不受控的独立浏览器窗口；将下载静默保存到指定目录；把网页报表直接截图或导出为 PDF。

#### 怎么操作 & 会看到什么效果
1. **测试 3 种新窗口策略**：切换顶部下拉框「`NewWindowRequested` 策略」后点击网页按钮：
   - **策略 1（当前页跳转）**：点 `target="_blank"` 按钮，直接在当前容器跳转（可点工具栏 **`回到测试页`** 返回）。
   - **策略 2（受控 WPF 子窗口）**：点 `target="_blank"` 或 `window.open()`，会弹出一个独立的受控 WPF 窗口承载目标页，且完整保留 `window.opener`。
   - **策略 3（系统默认浏览器）**：点网页紫色 **`外部链接`** 按钮，会唤起电脑默认浏览器（Edge/Chrome）打开外部网页（若点虚拟域名按钮，日志会提示外置浏览器不认识 `appassets.example`）。
2. **静默下载**：勾选「静默重定向下载到导出目录」，点击网页 **`下载示例报表 (CSV)`**，不会弹出浏览器下载气泡，文件直接静默写入 `%LocalAppData%\WebView2Demo_WPF\Exports\` 并在底部日志打印下载进度与最终路径（可点 **`打开导出目录`** 查看）。
3. **截图与导出 PDF**：点击 **`截图预览 (CapturePreview)`**，右侧预览框立刻显示网页高清 PNG 截图；点击 **`静默导出 PDF`**，直接生成带背景色的 PDF 文件到导出目录。

#### 代码怎么写会怎样

```csharp
// ❌ 错误写法：在 NewWindowRequested 里异步 await EnsureCoreWebView2Async 时不调用 GetDeferral()
// 后果：事件同步返回时 e.NewWindow 还是 null，WebView2 已经按默认行为弹出了不受控的新窗口，随后赋值 e.NewWindow 直接失效或抛异常。

// ✅ 正确写法：异步初始化子窗口前先获取 Deferral，完成后在 finally 中 Complete()
var deferral = e.GetDeferral();
try {
    popupWindow.Show();
    await childWebView.EnsureCoreWebView2Async(env);
    e.NewWindow = childWebView.CoreWebView2;
    e.Handled = true;
} finally {
    deferral.Complete();
}
```

- **对应源码**：[WindowDownloadPdfView.xaml.cs](WebView2Demo/Demo/Views/Classic/WindowDownloadPdfView.xaml.cs)、[window-download.html](WebView2Demo/Demo/WebAssets/window-download.html)

---

### 5. MVVM 解耦封装模式

**适用场景**：大型企业 WPF 架构，ViewModel 需要放在 `.NET Standard 2.0` 共享类库或编写单元测试，不能直接引用 `Microsoft.Web.WebView2.Wpf`。

#### 怎么操作 & 会看到什么效果
1. 点击 **`切到基础页`** / **`切到通信页`**，ViewModel 仅修改字符串属性 `TargetUrl`，页面自动完成导航，底部日志打印 `[VM NavigationCompleted]`。
2. 修改输入框文字，点击 **`VM 推送 WebMessage`**，网页内的消息框实时显示收到的 JSON；在网页点击「发送给 WPF」时，ViewModel 的 `WebMessageReceivedCommand` 被触发并打印 `[Web -> VM Command]`。
3. 点击 **`VM 读取页面标题`**，ViewModel 通过 `WebBridge.ExecuteScriptAsync("document.title")` 取回当前页面标题并输出到日志。

#### 代码怎么写会怎样

```csharp
// ❌ 错误写法：直接在 ViewModel 里声明 public WebView2 Browser { get; set; }
// 后果：ViewModel 强耦合 WPF 控件与 Windows UI 线程，无法放进 .NET Standard 2.0，也无法做单元测试。

// ✅ 正确写法：ViewModel 只依赖纯 C# 代理 WebViewBridgeProxy 与 ICommand，XAML 用 Attached Behavior 绑定
// XAML: mvvm:WebView2MvvmBehavior.Bridge="{Binding WebBridge}"
//       mvvm:WebView2MvvmBehavior.TargetUrl="{Binding TargetUrl}"
var raw = await WebBridge.ExecuteScriptAsync("document.title");
```

- **对应源码**：[MvvmPatternView.xaml](WebView2Demo/Demo/Views/Classic/MvvmPatternView.xaml)、[MvvmWebViewModel.cs](WebView2Demo/Demo/Mvvm/MvvmWebViewModel.cs)、[WebView2MvvmBehavior.cs](WebView2Demo/Demo/Mvvm/WebView2MvvmBehavior.cs)、[IWebViewBridge.cs](WebView2Demo/Demo/Mvvm/IWebViewBridge.cs)

---

### 6. Cookie/SSO 与多 Profile

**适用场景**：桌面端登录后将 Token 免密注入内嵌网页（SSO）；或同一软件同时登录多个店铺/账号互不串号。

#### 怎么操作 & 会看到什么效果
1. 左右两侧分别展示 **Profile A（持久化独立 Profile `AccountA`）** 与 **Profile B（无痕隔离 `AccountB`）**。
2. 点击 **`注入到左侧 Profile A`**，仅左侧网页的 `document.cookie` 出现 `wpf_sso_token=...`，右侧依然为 `(无 Cookie)`。
3. 分别在左右两个网页的输入框里输入不同账号名并点击 **`写入 Cookie & Storage`**，点击顶部 **`读取两侧 Cookie 对比`**，底部日志证明两侧的 Cookie 和 `localStorage` 完全隔离、互不干扰。
4. 点击 **`清空左侧 Cookie`**，仅清空左侧 Cookie，右侧状态保持不变。

#### 代码怎么写会怎样

```csharp
// ❌ 错误写法：所有实例都不传 ControllerOptions，共用默认 Profile
// 后果：同一 UserDataFolder 下所有 WebView2 共享 Cookie 和 LocalStorage，多账号必然串号。

// ✅ 正确写法：共享同一个 Environment（省进程），通过 CreateCoreWebView2ControllerOptions().ProfileName 隔离存储
var optionsA = env.CreateCoreWebView2ControllerOptions();
optionsA.ProfileName = "AccountA";
var optionsB = env.CreateCoreWebView2ControllerOptions();
optionsB.ProfileName = "AccountB";
optionsB.IsInPrivateModeEnabled = true; // 可选无痕隔离
await BrowserA.EnsureCoreWebView2Async(env, optionsA);
await BrowserB.EnsureCoreWebView2Async(env, optionsB);
```

- **对应源码**：[CookieAndProfileView.xaml.cs](WebView2Demo/Demo/Views/Classic/CookieAndProfileView.xaml.cs)、[cookie-profile.html](WebView2Demo/Demo/WebAssets/cookie-profile.html)

---

## 二、经典坑复现与解法逐页实战

### 坑 1：WPF 空域问题（Airspace）

**踩坑根因**：标准 `WebView2` 基于 `HwndHost`（独立 Win32 子窗口句柄），Windows 规定 HWND 永远绘制在同窗口 WPF 可视化树之上，导致所有同窗口 WPF 遮罩、悬浮条、圆角裁剪、透明度与旋转动画全部失效或被截断。

#### 怎么操作 & 会看到什么效果
页面上方有 4 个模式单选按钮，下方还有透明度/旋转滑块与模态弹窗按钮，建议按顺序切换对比：
1. **模式 0【坑复现】**：一进来就能看到上方红色 WPF 横幅的**下半截被网页硬生生切掉**；拖动透明度和旋转滑块，网页纹丝不动；点 **`打开 / 关闭 WPF 模态遮罩弹窗`**，中间白色弹窗被网页死死挡住（只能再点上方按钮关闭）。
2. **模式 1【推荐方案 A：`WebView2CompositionControl`】**：红色横幅**完整浮在网页上方**；网页外框呈现**真实圆角裁剪**；拖动透明度和旋转滑块，网页随滑块丝滑变半透明与旋转；打开模态弹窗时完美盖住网页且按钮可正常点击。
3. **模式 2【兼容方案 B：窗口跟随 `Popup`】**：点打开弹窗后，独立顶层 `Popup` 完美盖在标准 `WebView2` 之上；**拖动或缩放整个主窗口**，`AirspacePopupHelper` 会让浮层紧贴窗口移动不“飘走”；切到其他软件窗口时浮层会自动隐藏，切回时自动恢复。
4. **模式 3【弹窗方案 C：截图占位替换法】**：点打开弹窗瞬间，程序将网页画面截成静态图片并隐藏 `WebView2`，WPF 半透明模态弹窗完整盖在最上层，关闭后无感恢复真网页。

#### 三种主流方案取舍对比

| 对比维度 | 方案 A：`WebView2CompositionControl` | 方案 B：窗口跟随 `Popup` 浮层 | 方案 C：`CapturePreviewAsync` 截图占位 |
| --- | --- | --- | --- |
| **视觉与交互** | **最强**：真圆角、透明度、旋转动画、任意 WPF 浮层与网页同时交互 | **中等**：浮层可半透明，但网页本身无法圆角或旋转 | **受限**：弹窗期间网页画面静态冻结 |
| **性能开销** | 略高（多一层 GPU 纹理合成） | **极低**（原生 `HwndHost`） | **极低**（仅打开瞬间截图一次） |
| **系统/框架门槛** | 需 Win10 1809+（`.NET 8` 需 `net8.0-windows10.0.17763.0`+） | **无门槛**（Win7 / .NET Framework 全兼容） | **无门槛**（Win7 / .NET Framework 全兼容） |

#### 代码怎么写会怎样

```xml
<!-- ❌ 错误写法：在标准 WebView2 外面包 Border CornerRadius="18" ClipToBounds="True"，或直接叠 Grid 遮罩 -->
<!-- 后果：HwndHost 无视 WPF 裁剪与 ZIndex，遮罩被挡、圆角无效。 -->

<!-- ✅ 方案 A：使用合成控件 + 几何裁剪（或采用方案 B/C） -->
<wv2:WebView2CompositionControl x:Name="CompWebView" SizeChanged="CompWebView_SizeChanged" />
```

- **对应源码**：[AirspacePitfallView.xaml](WebView2Demo/Demo/Views/Pitfalls/AirspacePitfallView.xaml)、[AirspacePitfallView.xaml.cs](WebView2Demo/Demo/Views/Pitfalls/AirspacePitfallView.xaml.cs)、[AirspacePopupHelper.cs](WebView2Demo/Demo/Controls/AirspacePopupHelper.cs)

---

### 坑 2：UserDataFolder 权限与初始化竞态

**踩坑根因**：不指定 `UserDataFolder` 时默认在 `exe` 同目录生成数据目录，软件装进 `C:\Program Files\` 后普通用户无写权限直接崩溃；同目录传不同 `EnvironmentOptions` 报 `0x8007139F`；XAML 写 `Source` 后又调用 `EnsureCoreWebView2Async(customEnv)` 触发竞态异常。

#### 怎么操作 & 会看到什么效果
依次点击页面上方的 4 个按钮，左侧黑框日志会实时捕获并打印真实异常与解法：
1. **复现坑 A（只读目录）**：尝试在 `Program Files` 创建环境，普通权限下立刻捕获权限异常（若以管理员运行则会提示“管理员权限下可写，普通用户必崩”）。
2. **复现坑 B（参数冲突）**：同一 `UserDataFolder` 先用 `zh-CN` 初始化，再用 `en-US` 创建第二个实例，立刻捕获 `0x8007139F` 参数冲突异常。
3. **复现坑 C（`Source` 竞态）**：先赋 `Source` 再调 `EnsureCoreWebView2Async(sharedEnv)`，立刻捕获 `InvalidOperationException`。
4. **最佳实践**：右侧预览区加载出绿色「规范初始化成功」卡片，展示共享 `BrowserProcessId` 与 `%LocalAppData%` 规范路径。

#### 代码怎么写会怎样

```csharp
// ❌ 错误写法：每次打开页面都 new CoreWebView2EnvironmentOptions() 并 CreateAsync(..., defaultExeFolder)
// 后果：装到 Program Files 崩；不同页面 options 不一致报 0x8007139F。

// ✅ 正确写法：全进程使用 Lazy<Task<CoreWebView2Environment>> 单例，目录显式指向 %LocalAppData%
private static readonly Lazy<Task<CoreWebView2Environment>> SharedEnv =
    new(() => CoreWebView2Environment.CreateAsync(null, userDataFolderInLocalAppData, options));
```

- **对应源码**：[EnvironmentInitPitfallView.xaml.cs](WebView2Demo/Demo/Views/Pitfalls/EnvironmentInitPitfallView.xaml.cs)、[WebView2EnvironmentManager.cs](WebView2Demo/Demo/Services/WebView2EnvironmentManager.cs)

---

### 坑 3：TabControl 切换重置与进程泄漏

**踩坑根因**：WPF `TabControl` 搭配 `ContentTemplate` 时，切换 Tab 会卸载旧页面的视觉树并重建新控件，导致网页刷新、填写中的草稿丢失、定时器归零；关闭页签不调用 `Dispose()` 会导致 `msedgewebview2.exe` 进程残留泄漏。

#### 怎么操作 & 会看到什么效果
1. **模式【坑复现：原生 TabControl】**：在「原生 Tab 1」的文本框里输入几个字，观察页面存活秒数（例如跳到 8 秒），然后点「原生 Tab 2」再切回「原生 Tab 1」——**刚才输入的文字全部消失，秒数归零重算**。
2. **模式【最佳实践：保活容器】**：切换到此模式后，在「保活页签 1」输入草稿并向下滚动列表，然后切到「保活页签 2」再切回「保活页签 1」——**草稿文字与滚动位置完好无损**，顶部状态提示后台页签在隐藏期间自动调用了 `TrySuspendAsync()`（`IsSuspended=True` 释放内存/CPU），切回时通过 `Resume()` 瞬间唤醒。
3. **验证规范销毁**：点击 **`测试创建并规范 Dispose 临时实例`**，底部日志输出创建前、创建后、调用 `Dispose()` 后的 `msedgewebview2` 进程数量变化。

#### 代码怎么写会怎样

```csharp
// ❌ 错误写法：把 <wv2:WebView2 /> 放进 TabControl.ContentTemplate，且关闭窗口不调 Dispose()
// 后果：每次切 Tab 网页重载丢草稿；长期使用残留大量 msedgewebview2 进程。

// ✅ 正确写法：保活容器用 Visibility 切换 + 后台挂起 + 退出时解绑事件并 Dispose()
hiddenWv.Visibility = Visibility.Collapsed;
await hiddenWv.CoreWebView2.TrySuspendAsync();
// 切回时：
activeWv.Visibility = Visibility.Visible;
if (activeWv.CoreWebView2.IsSuspended) activeWv.CoreWebView2.Resume();
```

- **对应源码**：[TabLifecyclePitfallView.xaml.cs](WebView2Demo/Demo/Views/Pitfalls/TabLifecyclePitfallView.xaml.cs)、[tab-state.html](WebView2Demo/Demo/WebAssets/tab-state.html)

---

### 坑 4：暗色白屏、UI 线程死锁与快捷键被吞

**踩坑根因**：`WebView2.DefaultBackgroundColor` 默认是纯白，深色界面加载瞬间刺眼闪白；在 `WebMessageReceived` 同步写 `.Result`/`.Wait()` 会导致 COM 回调与 UI 线程互等死锁；网页获焦后会吞掉 `Ctrl+K`、`Esc`、`F5` 等快捷键。

#### 怎么操作 & 会看到什么效果
1. **白屏对比**：先取消勾选 **`修复白屏（DefaultBackgroundColor = #0F172A）`**，点击 **`重建 WebView2 对比加载闪烁`**，深色容器内初始化瞬间会出现明显刺眼的白色矩形；再重新勾选并点击重建，过渡平滑无白屏。
2. **异步无死锁**：点击网页里的 **`向 WPF 发消息并等待 WPF 异步回调 JS`**，WPF 收到消息后延迟 150ms 再异步调用 JS `onWpfAsyncReply`，界面全程流畅不卡死，网页和日志均显示回调成功。
3. **快捷键抢回**：点击网页里的深色输入框让焦点进入浏览器，分别按 **`Ctrl+K`**、**`Esc`**、**`F5`**，工具栏右侧绿色文字和底部日志立刻提示 WPF 成功拦截（若取消勾选「开启 WPF PreviewKeyDown 接管」，按键就会被浏览器自己吃掉，按 `F5` 会直接刷新网页）。

#### 代码怎么写会怎样

```csharp
// ❌ 错误写法：在 WebMessageReceived 中写 var res = core.ExecuteScriptAsync("...").Result;
// 后果：阻塞 WPF UI 线程，而 WebView2 需要 UI 线程派发异步结果，立刻永久死锁假死。

// ✅ 正确写法：设置深色背景 + Dispatcher.InvokeAsync 异步往返 + PreviewKeyDown 拦截快捷键
wv.DefaultBackgroundColor = System.Drawing.Color.FromArgb(255, 15, 23, 42);
_ = Dispatcher.InvokeAsync(async () => {
    var ack = await core.ExecuteScriptAsync($"window.onWpfAsyncReply({reply})");
});
```

- **对应源码**：[UiAndInputPitfallView.xaml.cs](WebView2Demo/Demo/Views/Pitfalls/UiAndInputPitfallView.xaml.cs)、[dark-ui.html](WebView2Demo/Demo/WebAssets/dark-ui.html)

---

### 坑 5：Runtime 缺失与渲染进程崩溃死白

**踩坑根因**：老旧/精简系统未安装 WebView2 Runtime 时控件初始化直接报错；前端脚本 OOM 或标签页进程意外退出后，页面会卡死或一片死白。

#### 怎么操作 & 会看到什么效果
1. 进入页面时顶部自动检测并显示本机 Runtime 版本（如绿色 `✔ 本机已安装 WebView2 Runtime: ...`）。
2. 观察网页内每秒跳动的实时时钟与存活秒数，然后点击 **`模拟渲染进程崩溃 (edge://crash)`**：
   - 若勾选了「开启渲染进程崩溃自动恢复」，页面会立刻弹出深色崩溃提示层（列出 `Kind`、`Reason`、`ExitCode`），**1.5 秒后自动重载恢复**，时钟与存活秒数重新从 0 开始跳动。
   - 若取消勾选自动恢复，崩溃提示层会停留在界面上，需点击 **`立即恢复页面`** 或 **`手动重载恢复`** 才恢复正常。

#### 代码怎么写会怎样

```csharp
// ❌ 错误写法：不检查 Runtime，也不监听 ProcessFailed；或直接把 WPF 崩溃提示层盖在标准 WebView2 上
// 后果：未装 Runtime 时直接崩溃闪退；渲染崩溃后留死白页，且 WPF 遮罩会被 WebView2 空域挡住。

// ✅ 正确写法：启动前 GetAvailableBrowserVersionString() 自检 + ProcessFailed 隐藏控件并显示恢复层
core.ProcessFailed += async (s, e) => {
    Browser.Visibility = Visibility.Collapsed;
    CrashOverlay.Visibility = Visibility.Visible;
    await Task.Delay(1500);
    CrashOverlay.Visibility = Visibility.Collapsed;
    Browser.Visibility = Visibility.Visible;
    Browser.CoreWebView2?.Navigate(_homeUrl);
};
```

- **对应源码**：[RuntimeAndRecoveryPitfallView.xaml.cs](WebView2Demo/Demo/Views/Pitfalls/RuntimeAndRecoveryPitfallView.xaml.cs)、[runtime-recovery.html](WebView2Demo/Demo/WebAssets/runtime-recovery.html)

---

### 坑 6：文件拖拽覆盖页面与真实路径获取

**踩坑根因**：默认将桌面 TXT/图片/PDF 拖进 WebView2 会直接导航打开该文件并冲掉当前业务页；即便前端 `drop` 事件阻止了默认跳转，浏览器沙箱也隐藏了文件的 `C:\...` 完整磁盘路径。

#### 怎么操作 & 会看到什么效果
先点击 **`生成示例文件并打开目录`**，方便把 `drag-test-sample.txt` 拖入页面：
1. **模式【推荐解法】**：把文件拖进蓝色虚线框，页面不会被跳转覆盖，网页内展示 JS 能看到的文件名/大小（`webkitFullPath` 被沙箱隐藏），而**WPF 底部日志通过 `CoreWebView2File.Path` 成功打印出完整的真实本地路径与字节大小**。
2. **模式【解法 A：`AllowExternalDrop = false`】**：网页提示变为灰色禁用状态，此时文件根本拖不进 WebView2（鼠标显示禁止图标）。
3. **模式【坑复现】**：网页提示变为红色警告，把 TXT/图片拖进页面，**WebView2 直接导航打开了该文件内容，整个业务页面被冲掉**（可点 **`回到拖拽测试页`** 恢复）。

#### 代码怎么写会怎样

```javascript
// 前端：阻止默认打开，并通过 WebView2 专有 API 把 File 对象传给 C#
window.addEventListener('drop', (e) => {
  e.preventDefault();
  const files = Array.from(e.dataTransfer.files || []);
  window.chrome.webview.postMessageWithAdditionalObjects({ type: 'files-dropped' }, files);
});
```

```csharp
// ❌ 错误写法：试图在 WebMessageAsJson 里解析文件路径（JS 沙箱下拿不到完整本地路径）
// ✅ 正确写法：若只需禁止拖入设 Browser.AllowExternalDrop = false；若需真实路径则读 e.AdditionalObjects
foreach (var obj in e.AdditionalObjects) {
    if (obj is CoreWebView2File file) {
        var realPath = file.Path; // 拿到完整的 C:\... 绝对路径
    }
}
```

- **对应源码**：[DragDropPitfallView.xaml.cs](WebView2Demo/Demo/Views/Pitfalls/DragDropPitfallView.xaml.cs)、[drag-drop.html](WebView2Demo/Demo/WebAssets/drag-drop.html)

---

## 三、跨框架（.NET 8 / .NET Framework 4.7.2 / .NET Standard 2.0）说明

- **为什么本项目使用 `net8.0-windows10.0.17763.0`？**
  标准 `WebView2` 及 `Popup`/截图占位方案在纯 `net8.0-windows` 下即可运行；但微软官方的 `WebView2CompositionControl` 内部调用了 WinRT 合成接口（`Microsoft.Windows.SDK.NET` + `WinRT.Runtime`），需要将项目目标 OS 版本设为 `10.0.17763.0`（Windows 10 1809）及以上才能在运行时正常加载。
- **`.NET Framework 4.7.2` 如何适配？**
  标准 `WebView2` 及 `Popup`/截图占位方案直接安装 `Microsoft.Web.WebView2` 即可；如需使用 `WebView2CompositionControl`，额外安装 NuGet 包 `Microsoft.Windows.SDK.Contracts` 并在 Win10 1809+ 上运行即可。
- **`.NET Standard 2.0` 如何适配？**
  `.NET Standard 2.0` 不包含 WPF UI 层，不能直接承载 WebView2 控件。请参考本项目的 `Demo\Mvvm` 模块：将 ViewModel 与 `IWebViewBridge` 抽象接口放在 `.NET Standard 2.0` 类库中，由上层 WPF 启动工程提供 `WebView2MvvmBehavior` 实现。
