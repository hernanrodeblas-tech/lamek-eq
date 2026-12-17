using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Threading;
using LamekEQ.App.Localization;
using LamekEQ.App.Services;

namespace LamekEQ.App;

/// <summary>In-app help (the user guide, see <see cref="HelpContent"/>): topic list with search, and the chosen topic.</summary>
public partial class HelpWindow : Window
{
    private IReadOnlyList<HelpTopic> _topics = [];
    private readonly List<Paragraph> _anchors = [];
    private int _scrollTo = -1;

    public HelpWindow()
    {
        InitializeComponent();
        LoadTopics();
        Loc.Instance.LanguageChanged += OnLanguageChanged;
        ThemeManager.Changed += RenderCurrent;
        Closed += (_, _) => { Loc.Instance.LanguageChanged -= OnLanguageChanged; ThemeManager.Changed -= RenderCurrent; };
    }

    private void LoadTopics()
    {
        var (topics, fallback) = HelpContent.Load(Loc.Instance.Language);
        _topics = topics;
        Fallback.Visibility = fallback ? Visibility.Visible : Visibility.Collapsed;
        ApplyFilter();
    }

    private void OnLanguageChanged()
    {
        int number = (Topics.SelectedItem as HelpTopic)?.Number ?? -1;
        LoadTopics();
        Select(number, -1);
    }

    /// <summary>Opens the topic of a dashboard card (or the first one), scrolled to its sub-heading if it has one.</summary>
    public void ShowFor(string? cardId)
    {
        var (section, sub) = HelpContent.TopicFor(cardId);
        Search.Text = "";
        Select(section, sub);
    }

    private void Select(int number, int subHeading)
    {
        _scrollTo = subHeading;
        var topic = Topics.Items.OfType<HelpTopic>().FirstOrDefault(t => t.Number == number) ?? Topics.Items.OfType<HelpTopic>().FirstOrDefault();
        if (ReferenceEquals(Topics.SelectedItem, topic)) RenderCurrent();
        else Topics.SelectedItem = topic;
        if (topic is not null) Topics.ScrollIntoView(topic);
    }

    private void OnSearch(object sender, TextChangedEventArgs e) => ApplyFilter();

    private void ApplyFilter()
    {
        var q = Search.Text.Trim();
        var selected = Topics.SelectedItem as HelpTopic;
        var shown = q.Length == 0 ? _topics
            : _topics.Where(t => t.Title.Contains(q, StringComparison.CurrentCultureIgnoreCase)
                                 || t.PlainText.Contains(q, StringComparison.CurrentCultureIgnoreCase)).ToList();
        Topics.ItemsSource = shown;
        Topics.SelectedItem = shown.FirstOrDefault(t => t.Number == selected?.Number) ?? shown.FirstOrDefault();
    }

    private void OnTopicChanged(object sender, SelectionChangedEventArgs e) => RenderCurrent();

    private void RenderCurrent()
    {
        if (Topics.SelectedItem is not HelpTopic topic) { Viewer.Document = null; return; }
        _anchors.Clear();
        Viewer.Document = HelpContent.Render(topic, ThemeManager.Current, _anchors);
        int target = _scrollTo;
        _scrollTo = -1;
        // After layout: to the requested sub-heading, otherwise to the top.
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            if (target >= 0 && target < _anchors.Count) _anchors[target].BringIntoView();
            else Viewer.Document?.Blocks.FirstBlock?.BringIntoView();
        });
    }
}
