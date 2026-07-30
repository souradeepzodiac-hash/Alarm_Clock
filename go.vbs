Set sh = CreateObject("WScript.Shell")
Set fso = CreateObject("Scripting.FileSystemObject")
sh.CurrentDirectory = "C:\Users\KIIT0001\AlarmClock"

logPath = "C:\Users\KIIT0001\AlarmClock\install-and-open-log.txt"
exeDesktop = "C:\Users\KIIT0001\OneDrive\Desktop\AlarmClock\AlarmClock.exe"
exePublish = "C:\Users\KIIT0001\AlarmClock\publish\AlarmClock.exe"
exeOut = "C:\Users\KIIT0001\AlarmClock\publish_out_manual\AlarmClock.exe"
exePrev = "C:\Users\KIIT0001\AlarmClock\publish_out_20267-02_224851\AlarmClock.exe"
exeBin = "C:\Users\KIIT0001\AlarmClock\AlarmClock\bin\Release\net10.0-windows\win-x64\AlarmClock.exe"

Function Launch(path)
  If fso.FileExists(path) Then
    sh.Run """" & path & """", 1, False
    Set log = fso.OpenTextFile(logPath, 2, True)
    log.WriteLine "=== GO.VBS LAUNCH " & Now & " ==="
    log.WriteLine "SUCCESS_EXE=" & path
    log.WriteLine "PROCESS_STARTED=true"
    log.WriteLine "LAUNCHED_FROM=go.vbs"
    log.Close
    Launch = True
  Else
    Launch = False
  End If
End Function

If Launch(exeDesktop) Then WScript.Quit 0
If Launch(exeOut) Then WScript.Quit 0
If Launch(exePrev) Then WScript.Quit 0
If Launch(exePublish) Then WScript.Quit 0
If Launch(exeBin) Then WScript.Quit 0

' No prebuilt — run full build bat (wait)
rc = sh.Run("C:\Windows\System32\cmd.exe /c ""C:\Users\KIIT0001\AlarmClock\manual-build-open.bat""", 1, True)
Set log = fso.OpenTextFile(logPath, 8, True)
log.WriteLine "GO_VBS_BUILD_RC=" & rc
log.WriteLine "GO_VBS_DONE=" & Now
log.Close
WScript.Quit rc
