# .NET MAUI 11.0.20: Editor with more than 5000 characters of text crashes on Android

Reproduction for a dotnet/maui issue (link to be added once the issue is filed).

An `Editor` whose `Text` is longer than 5000 characters when the page is created crashes the
app on Android with Microsoft.Maui.Controls 11.0.20:

```
java.lang.IndexOutOfBoundsException: setSpan (6000 ... 6000) ends beyond length 5000
```

The same project works with Microsoft.Maui.Controls 11.0.10.

## What is in this repository

The stock `dotnet new maui` template (.NET SDK 11.0.101) with three changes:

- `EditorLongTextCrash.csproj`: only the `net11.0-android` target is left, and
  `Microsoft.Maui.Controls` is pinned to `11.0.20` instead of `$(MauiVersion)`.
- `MainPage.xaml`: the page's content is a single `Editor`.
- `MainPage.xaml.cs`: the constructor sets 6000 characters of text on the `Editor`, and the
  lengths are written to logcat with the tag `EditorRepro`.

Everything else is the unchanged template.

## Steps

1. Start an Android emulator or connect a device with Android 12 or later.
2. Build and run:

   ```
   dotnet build -t:Run -f net11.0-android
   ```

3. Read the log:

   ```
   adb logcat -d -s EditorRepro AndroidRuntime
   ```

No interaction is needed. The crash happens when the first page is created.

## Expected

The page opens, and the log has both lines:

```
I EditorRepro: created: Editor.Text.Length=6000
I EditorRepro: loaded: Editor.Text.Length=6000, EditText.Length()=6000
```

This is what Microsoft.Maui.Controls 11.0.10 does. To check, change the version of
`Microsoft.Maui.Controls` in `EditorLongTextCrash.csproj` to `11.0.10` and run again.

## Actual, with 11.0.20

The app closes at start. Output of an Android 14 emulator (API 34, x86_64), with timestamps
and process ids removed and the frames marked `[...]` left out:

```
I EditorRepro: created: Editor.Text.Length=6000
E AndroidRuntime: FATAL EXCEPTION: main
E AndroidRuntime: Process: com.companyname.editorlongtextcrash, PID: 6204
E AndroidRuntime: java.lang.IndexOutOfBoundsException: setSpan (6000 ... 6000) ends beyond length 5000
E AndroidRuntime: 	at android.text.SpannableStringBuilder.checkRange(SpannableStringBuilder.java:1326)
E AndroidRuntime: 	at android.text.SpannableStringBuilder.setSpan(SpannableStringBuilder.java:685)
E AndroidRuntime: 	at android.text.SpannableStringBuilder.setSpan(SpannableStringBuilder.java:677)
E AndroidRuntime: 	at androidx.emoji2.text.SpannableBuilder.setSpan(SpannableBuilder.java:136)
E AndroidRuntime: 	at android.text.Selection.setSelection(Selection.java:95)
E AndroidRuntime: 	at android.text.Selection.setSelection(Selection.java:79)
E AndroidRuntime: 	at android.widget.EditText.setSelection(EditText.java:156)
E AndroidRuntime: 	at crc6452ffdc5b34af3a0f.NavigationViewFragment.n_onCreateView(Native Method)
[...]
```

The managed stack is in the same log under the tag `MonoDroid` (`adb logcat -d -s MonoDroid`):

```
Java.Lang.IndexOutOfBoundsException: setSpan (6000 ... 6000) ends beyond length 5000
   [...]
   at Android.Widget.EditText.SetSelection(Int32 start, Int32 stop)
   at Microsoft.Maui.Platform.EditTextExtensions.SetInputType(EditText editText, ITextInput textInput) in /_/src/Core/src/Platform/Android/EditTextExtensions.cs:line 436
   at Microsoft.Maui.Platform.EditTextExtensions.UpdateIsReadOnly(EditText editText, IEditor editor) in /_/src/Core/src/Platform/Android/EditTextExtensions.cs:line 201
   at Microsoft.Maui.Handlers.EditorHandler.MapIsReadOnly(IEditorHandler handler, IEditor editor) in /_/src/Core/src/Handlers/Editor/EditorHandler.Android.cs:line 85
   [...]
   at Microsoft.Maui.PropertyMapper.UpdateProperties(IElementHandler viewHandler, IElement virtualView) in /_/src/Core/src/PropertyMapper.cs:line 196
   at Microsoft.Maui.Handlers.ElementHandler.SetVirtualView(IElement view) in /_/src/Core/src/Handlers/Element/ElementHandler.cs:line 127
   [...]
```

## Workaround

Install MAUI's length filter before the mappings that change the input type, for example in
the `App` constructor (needs `using Microsoft.Maui.Platform;`):

```csharp
#if ANDROID
Action<Microsoft.Maui.Handlers.IEditorHandler, IEditor> installEditorLengthFilter = (handler, editor) =>
    handler.PlatformView?.SetLengthFilter(editor.MaxLength);
Microsoft.Maui.Handlers.EditorHandler.Mapper.PrependToMapping(nameof(IEditor.IsReadOnly), installEditorLengthFilter);
Microsoft.Maui.Handlers.EditorHandler.Mapper.PrependToMapping(nameof(IEditor.Keyboard), installEditorLengthFilter);
#endif
```

Android only installs its own 5000-character filter when the `EditText` has no length filter
yet, so with this in place the text is not cut and nothing crashes.
