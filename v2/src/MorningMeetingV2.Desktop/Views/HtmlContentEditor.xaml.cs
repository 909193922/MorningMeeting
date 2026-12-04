using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using HandyControl.Controls;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;

namespace MorningMeetingV2.Desktop.Views;

public partial class HtmlContentEditor : UserControl
{
    private const string EditorPage = """
        <!DOCTYPE html>
        <html>
        <head>
        <meta charset="utf-8">
        <style>
          html, body { height: 100%; margin: 0; background: #fff; }
          #editor {
            box-sizing: border-box;
            min-height: 100%;
            padding: 12px;
            outline: none;
            font-family: "Microsoft YaHei", sans-serif;
            font-size: 14px;
            line-height: 1.6;
          }
          #editor img { max-width: 100%; height: auto; }
        </style>
        </head>
        <body>
        <div id="editor" contenteditable="true"></div>
        <script>
        const editor = document.getElementById('editor');
        let savedRange = null;
        function rangeInsideEditor(range) {
          return !!(range && range.startContainer && editor.contains(range.startContainer));
        }
        function rememberSelection() {
          const sel = window.getSelection();
          if (!sel || sel.rangeCount === 0) return;
          const range = sel.getRangeAt(0);
          if (rangeInsideEditor(range)) savedRange = range.cloneRange();
        }
        function setHtml(html) {
          failedSrc = {};
          editor.innerHTML = html || '';
          savedRange = null;
          var stale = editor.querySelectorAll('img[data-local-failed]');
          for (var i = 0; i < stale.length; i++)
            stale[i].removeAttribute('data-local-failed');
        }
        function setEditable(on) {
          editor.contentEditable = on ? 'true' : 'false';
        }
        function getHtml() { return editor.innerHTML; }
        function pendingPasteCount() {
          return editor.querySelectorAll('img[data-paste-id]').length;
        }
        function placeCaretAfter(node) {
          const range = document.createRange();
          range.setStartAfter(node);
          range.collapse(true);
          const sel = window.getSelection();
          sel.removeAllRanges();
          sel.addRange(range);
          savedRange = range.cloneRange();
        }
        function insertImage(url) {
          if (document.activeElement === editor) rememberSelection();
          editor.focus();
          let range = rangeInsideEditor(savedRange) ? savedRange : null;
          if (!range) {
            range = document.createRange();
            range.selectNodeContents(editor);
            range.collapse(false);
          }
          const sel = window.getSelection();
          sel.removeAllRanges();
          sel.addRange(range);
          const img = document.createElement('img');
          img.src = url;
          range.deleteContents();
          range.insertNode(img);
          placeCaretAfter(img);
        }
        document.addEventListener('selectionchange', function () {
          if (document.hasFocus()) rememberSelection();
        });
        editor.addEventListener('keyup', rememberSelection);
        editor.addEventListener('mouseup', rememberSelection);
        editor.addEventListener('paste', function () {
          setTimeout(collectLocalImages, 0);
          setTimeout(collectLocalImages, 300);
        });
        var pasteSeq = 0;
        var failedSrc = {};
        var chunkSize = 200000;
        function isLocalSrc(src) {
          return src.indexOf('blob:') === 0 || src.indexOf('data:') === 0 || src.indexOf('file:') === 0;
        }
        function apiOrigin() {
          try { return new URL(window.apiBase || '').origin; } catch (e) { return ''; }
        }
        function isKnownUpload(src) {
          try {
            var url = new URL(src, window.apiBase || undefined);
            if (url.protocol !== 'http:' && url.protocol !== 'https:') return false;
            if (url.pathname.indexOf('/uploads/') !== 0) return false;
            var host = url.hostname;
            if (host === 'localhost' || host === '127.0.0.1' || host === '0.0.0.0') return true;
            var own = apiOrigin();
            return !!own && url.origin === own;
          } catch (e) { return false; }
        }
        function rewriteUpload(src) {
          if (!window.apiBase) return src;
          try {
            var url = new URL(src, window.apiBase);
            var own = new URL(window.apiBase);
            if (url.origin === own.origin) return url.href;
            url.protocol = own.protocol;
            url.host = own.host;
            return url.href;
          } catch (e) { return src; }
        }
        function isRemoteImage(src) {
          if (src.indexOf('http:') !== 0 && src.indexOf('https:') !== 0) return false;
          try {
            var own = apiOrigin();
            return !own || new URL(src).origin !== own;
          } catch (e) { return false; }
        }
        function collectLocalImages() {
          var imgs = editor.querySelectorAll('img');
          for (var i = 0; i < imgs.length; i++) {
            var img = imgs[i];
            var src = img.getAttribute('src') || '';
            if (!src || img.getAttribute('data-paste-id') || failedSrc[src] || isKnownUpload(src))
              continue;
            if (!isLocalSrc(src) && !isRemoteImage(src))
              continue;
            var id = 'p' + (++pasteSeq);
            img.setAttribute('data-paste-id', id);
            if (isRemoteImage(src)) {
              window.chrome.webview.postMessage(JSON.stringify({
                type: 'replace-remote-url',
                id: id,
                url: src
              }));
              continue;
            }
            if (src.indexOf('file:') === 0) {
              window.chrome.webview.postMessage(JSON.stringify({
                type: 'replace-local-file',
                id: id,
                path: src
              }));
              continue;
            }
            readLocalImage(id, src);
          }
        }
        function postDataUrl(id, dataUrl, name) {
          try {
            var total = Math.max(1, Math.ceil(dataUrl.length / chunkSize));
            for (var i = 0; i < total; i++) {
              window.chrome.webview.postMessage(JSON.stringify({
                type: 'replace-local-chunk',
                id: id,
                name: name || 'paste.png',
                index: i,
                total: total,
                data: dataUrl.substr(i * chunkSize, chunkSize)
              }));
            }
          } catch (e) {
            finishLocalImage(id, '');
          }
        }
        function readLocalImage(id, src) {
          if (src.indexOf('data:') === 0) {
            postDataUrl(id, src, 'paste.png');
            return;
          }
          fetch(src).then(function (res) { return res.blob(); }).then(function (blob) {
            var reader = new FileReader();
            reader.onload = function () {
              var ext = blob.type === 'image/jpeg' ? 'jpg'
                : blob.type === 'image/gif' ? 'gif'
                : blob.type === 'image/webp' ? 'webp'
                : 'png';
              postDataUrl(id, reader.result || '', 'paste.' + ext);
            };
            reader.onerror = function () { finishLocalImage(id, ''); };
            reader.readAsDataURL(blob);
          }).catch(function () { finishLocalImage(id, ''); });
        }
        function finishLocalImage(id, url) {
          var img = editor.querySelector('img[data-paste-id="' + id + '"]');
          if (!img) return;
          var src = img.getAttribute('src') || '';
          if (url) img.setAttribute('src', url);
          else if (src) failedSrc[src] = 1;
          img.removeAttribute('data-paste-id');
          img.removeAttribute('data-local-failed');
        }
        </script>
        </body>
        </html>
        """;

    private const string PreviewPage = """
        <!DOCTYPE html>
        <html>
        <head>
        <meta charset="utf-8">
        <style>
          html, body { margin: 0; background: #fff; }
          #view {
            box-sizing: border-box;
            min-height: 100vh;
            padding: 12px;
            font-family: "Microsoft YaHei", sans-serif;
            font-size: 14px;
            line-height: 1.6;
          }
          #view img { max-width: 100%; height: auto; }
        </style>
        </head>
        <body>
        <div id="view"></div>
        <script>
        function setHtml(html) { document.getElementById('view').innerHTML = html || ''; }
        </script>
        </body>
        </html>
        """;

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Dictionary<string, PasteChunks> _chunks = new();
    private Task? _coreTask;
    private bool _coreReady;
    private bool _editorPage;
    private bool _preview;
    private bool _readOnly;
    private bool _previewPageReady;
    private bool _pending;
    private int _showVersion;
    private string _html = "";
    private Task? _navigateTask;
    private TaskCompletionSource<bool>? _navTcs;

    public string? ServerBaseUrl { get; set; }

    public Func<string, Task<string?>>? UploadLocalFile { get; set; }

    public event EventHandler? SaveRequested;

    public HtmlContentEditor()
    {
        InitializeComponent();
    }

    public void SetReadOnly(bool readOnly)
    {
        _readOnly = readOnly;
        InsertImageButton.IsEnabled = !readOnly;
        SaveContentButton.IsEnabled = !readOnly;
        if (_editorPage && !_preview && Browser.CoreWebView2 is not null)
            _ = Browser.CoreWebView2.ExecuteScriptAsync($"setEditable({(readOnly ? "false" : "true")})");
    }

    public async Task SetHtmlAsync(string? html)
    {
        _html = RewriteSavedImageHosts(html ?? "");
        if (!IsVisible)
        {
            _pending = true;
            return;
        }

        await ShowCurrentAsync();
    }

    public Task<string> GetHtmlAsync() => ReadHtmlAsync(waitForUploads: false);

    public Task<string> GetHtmlForSaveAsync() => ReadHtmlAsync(waitForUploads: true);

    private async Task<string> ReadHtmlAsync(bool waitForUploads)
    {
        if (_preview || !_editorPage || Browser.CoreWebView2 is null)
            return _html;

        try
        {
            if (waitForUploads)
            {
                var deadline = DateTime.UtcNow.AddSeconds(60);
                var uploadsFinished = false;
                while (DateTime.UtcNow < deadline)
                {
                    var pendingRaw = await Browser.CoreWebView2.ExecuteScriptAsync("pendingPasteCount()");
                    if (pendingRaw?.Trim() == "0")
                    {
                        uploadsFinished = true;
                        break;
                    }

                    await Task.Delay(100);
                }

                if (!uploadsFinished)
                    Growl.Warning("部分粘贴图片尚未上传完成。");
            }

            var raw = await Browser.CoreWebView2.ExecuteScriptAsync("getHtml()");
            if (!string.IsNullOrWhiteSpace(raw) && raw != "null")
                _html = JsonSerializer.Deserialize<string>(raw) ?? "";
        }
        catch
        {
            // Keep the last snapshot when the page is navigating.
        }

        return _html;
    }

    private string RewriteSavedImageHosts(string html)
    {
        if (string.IsNullOrEmpty(html) || string.IsNullOrWhiteSpace(ServerBaseUrl))
            return html;
        if (!Uri.TryCreate(ServerBaseUrl, UriKind.Absolute, out var own))
            return html;

        return Regex.Replace(
            html,
            "src\\s*=\\s*([\"'])(.*?)\\1",
            match =>
            {
                var src = match.Groups[2].Value;
                if (!Uri.TryCreate(src, UriKind.Absolute, out var uri)
                    || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
                    || !uri.AbsolutePath.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase)
                    || uri.Host is not ("0.0.0.0" or "localhost" or "127.0.0.1"))
                    return match.Value;

                var rewritten = new UriBuilder(uri)
                {
                    Scheme = own.Scheme,
                    Host = own.Host,
                    Port = own.Port
                }.Uri.ToString();
                return $"src={match.Groups[1].Value}{rewritten}{match.Groups[1].Value}";
            },
            RegexOptions.IgnoreCase);
    }

    private async void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!IsVisible || !_pending)
            return;
        _pending = false;
        try
        {
            await ShowCurrentAsync();
        }
        catch (Exception ex)
        {
            ShowFallback(ex.Message);
        }
    }

    private Task ShowCurrentAsync() => _preview ? ShowPreviewHtmlAsync() : ShowEditorAsync();

    private async Task ShowPreviewHtmlAsync()
    {
        if (!IsVisible)
        {
            _pending = true;
            return;
        }

        _pending = false;
        var version = ++_showVersion;
        await EnsureCoreAsync();
        if (version != _showVersion || !_preview)
            return;
        if (!_previewPageReady)
        {
            _navigateTask ??= BeginNavigate(PreviewPage);
            await _navigateTask;
            if (version != _showVersion || !_preview)
                return;
            _previewPageReady = true;
            _navigateTask = null;
        }

        await ApplyPreviewHtmlAsync();
    }

    private async Task ShowEditorAsync()
    {
        if (!IsVisible)
        {
            _pending = true;
            return;
        }

        _pending = false;
        var version = ++_showVersion;
        await EnsureCoreAsync();
        if (version != _showVersion || _preview)
            return;
        if (!_editorPage)
        {
            _navigateTask ??= BeginNavigate(EditorPage);
            await _navigateTask;
            if (version != _showVersion || _preview)
                return;
            _editorPage = true;
            _navigateTask = null;
        }

        await ApplyEditorHtmlAsync();
    }

    private Task BeginNavigate(string document)
    {
        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var previous = _navTcs;
        _navTcs = tcs;
        Browser.NavigateToString(document);
        previous?.TrySetResult(true);
        return tcs.Task;
    }

    private Task ApplyEditorHtmlAsync() =>
        Browser.CoreWebView2!.ExecuteScriptAsync(
            $"window.apiBase = {JsonSerializer.Serialize(ServerBaseUrl ?? "")}; setHtml({JsonSerializer.Serialize(_html)}); setEditable({(_readOnly ? "false" : "true")});");

    private Task ApplyPreviewHtmlAsync() =>
        Browser.CoreWebView2!.ExecuteScriptAsync($"setHtml({JsonSerializer.Serialize(_html)});");

    private async Task EnsureCoreAsync()
    {
        if (_coreReady)
            return;
        _coreTask ??= InitCoreAsync();
        try
        {
            await _coreTask;
            _coreReady = true;
        }
        catch
        {
            _coreTask = null;
            throw;
        }
    }

    private async Task InitCoreAsync()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MorningMeetingV2",
            "webview2");
        Directory.CreateDirectory(folder);
        var env = await CoreWebView2Environment.CreateAsync(null, folder);
        await Browser.EnsureCoreWebView2Async(env);
        Browser.CoreWebView2.WebMessageReceived += OnWebMessage;
        Browser.CoreWebView2.NavigationCompleted += (_, _) => _navTcs?.TrySetResult(true);
        Browser.CoreWebView2.Settings.IsStatusBarEnabled = false;
        Browser.CoreWebView2.Settings.AreDevToolsEnabled = false;
    }

    private async void InsertImage_Click(object sender, RoutedEventArgs e)
    {
        if (_preview || _readOnly)
            return;
        var dialog = new OpenFileDialog
        {
            Filter = "图片|*.jpg;*.jpeg;*.png;*.webp;*.gif",
            Title = "插入图片"
        };
        if (dialog.ShowDialog() != true)
            return;
        await _gate.WaitAsync();
        try
        {
            var url = await UploadPathAsync(dialog.FileName);
            if (!string.IsNullOrWhiteSpace(url))
                await InsertImageAsync(url);
        }
        catch (Exception ex)
        {
            Growl.Warning(ex.Message);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async void Preview_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!_preview)
            {
                _html = await GetHtmlAsync();
                _preview = true;
                _editorPage = false;
                _previewPageReady = false;
                _navigateTask = null;
                PreviewButton.Content = "返回编辑";
                await ShowPreviewHtmlAsync();
            }
            else
            {
                _preview = false;
                _previewPageReady = false;
                _editorPage = false;
                _navigateTask = null;
                PreviewButton.Content = "预览";
                await ShowEditorAsync();
            }
        }
        catch (Exception ex)
        {
            ShowFallback(ex.Message);
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (_readOnly)
            return;
        SaveRequested?.Invoke(this, EventArgs.Empty);
    }

    private async void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        string json;
        try
        {
            json = e.TryGetWebMessageAsString();
        }
        catch
        {
            return;
        }

        await _gate.WaitAsync();
        string? pasteId = null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            var type = doc.RootElement.GetProperty("type").GetString();
            if (_preview || type is not ("replace-local-chunk" or "replace-local-file" or "replace-remote-url"))
                return;
            pasteId = doc.RootElement.GetProperty("id").GetString() ?? "";
            string? url = type switch
            {
                "replace-local-file" => await UploadPathAsync(ToLocalPath(doc.RootElement.GetProperty("path").GetString() ?? "")),
                "replace-remote-url" => await DownloadAndUploadAsync(doc.RootElement.GetProperty("url").GetString() ?? ""),
                _ => await TakeCompletedDataUrlAsync(pasteId, doc.RootElement)
            };
            if (type == "replace-local-chunk" && url is null && _chunks.ContainsKey(pasteId))
            {
                pasteId = null;
                return;
            }

            _chunks.Remove(pasteId);
            await FinishLocalImageAsync(pasteId, url);
            pasteId = null;
        }
        catch (Exception ex)
        {
            Growl.Warning(ex.Message);
            if (!string.IsNullOrEmpty(pasteId))
                await FinishLocalImageAsync(pasteId, null);
        }
        finally
        {
            _gate.Release();
        }
    }

    private Task<string?> TakeCompletedDataUrlAsync(string id, JsonElement message)
    {
        var total = message.GetProperty("total").GetInt32();
        var index = message.GetProperty("index").GetInt32();
        if (total <= 0 || index < 0 || index >= total)
            return Task.FromResult<string?>(null);
        if (!_chunks.TryGetValue(id, out var bag) || bag.Parts.Length != total)
        {
            bag = new PasteChunks
            {
                Name = message.TryGetProperty("name", out var name) ? name.GetString() ?? "paste.png" : "paste.png",
                Parts = new string[total]
            };
            _chunks[id] = bag;
        }

        if (bag.Parts[index] is null)
        {
            bag.Parts[index] = message.GetProperty("data").GetString() ?? "";
            bag.Received++;
        }

        if (bag.Received < total)
            return Task.FromResult<string?>(null);
        _chunks.Remove(id);
        var dataUrl = string.Concat(bag.Parts!);
        return UploadDataUrlAsync(dataUrl, bag.Name);
    }

    private async Task FinishLocalImageAsync(string id, string? url)
    {
        if (Browser.CoreWebView2 is null || _preview)
            return;
        await Browser.CoreWebView2.ExecuteScriptAsync(
            $"finishLocalImage({JsonSerializer.Serialize(id)}, {JsonSerializer.Serialize(url ?? "")})");
    }

    private static string ToLocalPath(string path)
    {
        if (Uri.TryCreate(path, UriKind.Absolute, out var uri) && uri.IsFile)
            return uri.LocalPath;
        return path;
    }

    private async Task InsertImageAsync(string url)
    {
        if (_preview)
            return;
        await ShowEditorAsync();
        await Browser.CoreWebView2!.ExecuteScriptAsync($"insertImage({JsonSerializer.Serialize(url)})");
    }

    private static readonly HttpClient DownloadHttp = new() { Timeout = TimeSpan.FromSeconds(30) };

    private async Task<string?> DownloadAndUploadAsync(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            return null;
        using var response = await DownloadHttp.GetAsync(uri);
        response.EnsureSuccessStatusCode();
        var bytes = await response.Content.ReadAsByteArrayAsync();
        var mediaType = response.Content.Headers.ContentType?.MediaType;
        var ext = mediaType switch
        {
            "image/jpeg" => ".jpg",
            "image/gif" => ".gif",
            "image/webp" => ".webp",
            "image/png" => ".png",
            _ => Path.GetExtension(uri.AbsolutePath)
        };
        if (string.IsNullOrEmpty(ext) || ext.Length > 8)
            ext = ".png";
        var temp = Path.Combine(Path.GetTempPath(), "mm-" + Guid.NewGuid().ToString("N") + ext);
        await File.WriteAllBytesAsync(temp, bytes);
        try
        {
            return await UploadPathAsync(temp);
        }
        finally
        {
            try { File.Delete(temp); } catch { /* temp file is disposable */ }
        }
    }

    private async Task<string?> UploadPathAsync(string path)
    {
        if (UploadLocalFile is null)
            throw new InvalidOperationException("未连接上传。");
        return await UploadLocalFile(path);
    }

    private async Task<string?> UploadDataUrlAsync(string dataUrl, string name)
    {
        var comma = dataUrl.IndexOf(',');
        if (comma < 0)
            return null;
        var bytes = Convert.FromBase64String(dataUrl[(comma + 1)..]);
        var ext = Path.GetExtension(name);
        if (string.IsNullOrEmpty(ext))
        {
            ext = dataUrl.StartsWith("data:image/jpeg", StringComparison.OrdinalIgnoreCase) ? ".jpg"
                : dataUrl.StartsWith("data:image/gif", StringComparison.OrdinalIgnoreCase) ? ".gif"
                : dataUrl.StartsWith("data:image/webp", StringComparison.OrdinalIgnoreCase) ? ".webp"
                : ".png";
        }

        var temp = Path.Combine(Path.GetTempPath(), "mm-" + Guid.NewGuid().ToString("N") + ext);
        await File.WriteAllBytesAsync(temp, bytes);
        try
        {
            return await UploadPathAsync(temp);
        }
        finally
        {
            try { File.Delete(temp); } catch { /* temp file is disposable */ }
        }
    }

    private sealed class PasteChunks
    {
        public string Name { get; init; } = "paste.png";
        public required string?[] Parts { get; init; }
        public int Received { get; set; }
    }

    private void ShowFallback(string message)
    {
        FallbackText.Text = "WebView2 运行库不可用：" + message;
        FallbackText.Visibility = Visibility.Visible;
        Growl.Warning(FallbackText.Text);
    }
}
