namespace EditorLongTextCrash;

public partial class MainPage : ContentPage
{
	public MainPage()
	{
		InitializeComponent();

		// The text is set before the Editor has a handler. Any length over 5000 characters shows the problem.
		LongEditor.Text = new string('a', 6000);
		Android.Util.Log.Info("EditorRepro", $"created: Editor.Text.Length={LongEditor.Text.Length}");

		Loaded += (s, e) =>
		{
			var editText = (Android.Widget.EditText)LongEditor.Handler!.PlatformView!;
			Android.Util.Log.Info("EditorRepro", $"loaded: Editor.Text.Length={LongEditor.Text.Length}, EditText.Length()={editText.Length()}");
		};
	}
}
