import { dotnet } from './_framework/dotnet.js'

const is_browser = typeof window != "undefined";
if (!is_browser) throw new Error(`Expected to be running in a browser`);

const dotnetRuntime = await dotnet
    .withDiagnosticTracing(false)
    .withApplicationArgumentsFromQuery()
    .create();

const config = dotnetRuntime.getConfig();

// Avalonia creates its <canvas> in #out as soon as the app boots; drop the
// static splash at that point so the editor is visible.
function dismissSplash() {
    if (!document.querySelector('#out canvas')) {
        requestAnimationFrame(dismissSplash);
        return;
    }
    document.querySelector('.dq9-splash')?.remove();
}
requestAnimationFrame(dismissSplash);

await dotnetRuntime.runMain(config.mainAssemblyName, [globalThis.location.href]);
