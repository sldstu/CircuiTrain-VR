$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class UnityPreviewWindow {
  [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left,Top,Right,Bottom; }
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h,out Rect r);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h,int cmd);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h,IntPtr p);
  [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
  [DllImport("user32.dll")] public static extern bool AttachThreadInput(uint a,uint b,bool attach);
}
'@
$editor=Get-Process Unity | Where-Object { $_.MainWindowTitle -like 'CircuiTrain-VR - *' } | Select-Object -First 1
if(!$editor) { throw 'CircuiTrain Unity window not found.' }
[UnityPreviewWindow]::ShowWindow($editor.MainWindowHandle,9) | Out-Null
$foregroundThread=[UnityPreviewWindow]::GetWindowThreadProcessId([UnityPreviewWindow]::GetForegroundWindow(),[IntPtr]::Zero)
$captureThread=[UnityPreviewWindow]::GetCurrentThreadId()
try {
  if($captureThread -ne $foregroundThread) { [UnityPreviewWindow]::AttachThreadInput($captureThread,$foregroundThread,$true) | Out-Null }
  [UnityPreviewWindow]::SetForegroundWindow($editor.MainWindowHandle) | Out-Null
} finally {
  if($captureThread -ne $foregroundThread) { [UnityPreviewWindow]::AttachThreadInput($captureThread,$foregroundThread,$false) | Out-Null }
}
Start-Sleep -Milliseconds 400
if([UnityPreviewWindow]::GetForegroundWindow() -ne $editor.MainWindowHandle) { throw 'Unity did not gain focus. No screen capture was taken.' }
$rect=New-Object UnityPreviewWindow+Rect
[UnityPreviewWindow]::GetWindowRect($editor.MainWindowHandle,[ref]$rect) | Out-Null
$shot=New-Object System.Drawing.Bitmap(($rect.Right-$rect.Left),($rect.Bottom-$rect.Top))
$graphics=[System.Drawing.Graphics]::FromImage($shot)
try {
  $graphics.CopyFromScreen($rect.Left,$rect.Top,0,0,$shot.Size)
  $shot.Save((Join-Path (Split-Path $PSScriptRoot -Parent) 'Temp/login-unity-window.png'),[System.Drawing.Imaging.ImageFormat]::Png)
} finally { $graphics.Dispose(); $shot.Dispose() }
