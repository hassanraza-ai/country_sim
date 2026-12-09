using Godot;
using Sovereign.Core;

namespace Sovereign.Game;

public partial class GuidePanel : ColorRect
{
    private readonly HarborBriefings content = HarborBriefings.V1;
    private Campaign campaign = null!;
    private TabContainer pages = null!;
    private OptionButton hintPicker = null!;
    private OptionButton personPicker = null!;
    private OptionButton termPicker = null!;
    private OptionButton issuePicker = null!;
    private LineEdit query = null!;
    private Label advice = null!;
    private Label biography = null!;
    private Label definition = null!;
    private Label stories = null!;
    private TextureRect advisorPortrait = null!;
    private TextureRect characterPortrait = null!;

    public override void _Ready()
    {
        pages = GetNode<TabContainer>("%GuidePages");
        hintPicker = GetNode<OptionButton>("%HintPicker");
        personPicker = GetNode<OptionButton>("%PersonPicker");
        termPicker = GetNode<OptionButton>("%TermPicker");
        issuePicker = GetNode<OptionButton>("%IssuePicker");
        query = GetNode<LineEdit>("%GlossaryQuery");
        advice = GetNode<Label>("%AdvisorText");
        biography = GetNode<Label>("%CharacterBio");
        definition = GetNode<Label>("%GlossaryDefinition");
        stories = GetNode<Label>("%HeraldStories");
        advisorPortrait = GetNode<TextureRect>("%AdvisorPortrait");
        characterPortrait = GetNode<TextureRect>("%CharacterPortrait");
        GetNode<Button>("%CloseGuide").Pressed += Hide;
        hintPicker.ItemSelected += _ => ShowAdvice();
        personPicker.ItemSelected += _ => ShowPerson();
        termPicker.ItemSelected += _ => ShowTerm();
        issuePicker.ItemSelected += _ => ShowEdition();
        query.TextChanged += _ => FilterGlossary();

        for (int index = 0; index < content.Characters.Length; index++)
            personPicker.AddItem(content.Characters[index].Name, index);
        personPicker.Select(0);
    }

    public void Open(Campaign current, bool herald = false)
    {
        campaign = current;
        pages.CurrentTab = herald ? 3 : 0;
        var relevant = content.AdviceFor(campaign.World);
        var ordered = relevant.Concat(content.Hints.Where(hint => !relevant.Contains(hint)));
        hintPicker.Clear();
        foreach (var hint in ordered)
            hintPicker.AddItem(hint.Title, hint.Id);
        hintPicker.Select(0);
        ShowAdvice();
        ShowPerson();
        FilterGlossary();

        issuePicker.Clear();
        var editions = campaign.World.Events?.Newspaper ?? [];
        for (int index = editions.Length - 1; index >= 0; index--)
            issuePicker.AddItem($"{editions[index].Month:MMMM yyyy}", index);
        issuePicker.Disabled = editions.IsEmpty;
        if (editions.IsEmpty)
            issuePicker.AddItem("No published issues");
        issuePicker.Select(0);
        ShowEdition();
        Show();
        GetNode<Button>("%CloseGuide").GrabFocus();
    }

    internal static Texture2D? Portrait(HarborCharacter character) =>
        ResourceLoader.Load<Texture2D>($"res://portraits/{character.Id}.webp");

    private void ShowAdvice()
    {
        var hint = content.Hints.Single(item => item.Id == hintPicker.GetSelectedId());
        var speaker = content.Character(hint.CharacterId);
        advisorPortrait.Texture = Portrait(speaker);
        advice.Text = $"{speaker.Name} · {speaker.Role}\n\n{hint.Advice}";
    }

    private void ShowPerson()
    {
        var person = content.Characters[personPicker.GetSelectedId()];
        characterPortrait.Texture = Portrait(person);
        biography.Text = $"{person.Role}\n\n{person.Biography}";
    }

    private void FilterGlossary()
    {
        termPicker.Clear();
        string search = query.Text.Trim();
        for (int index = 0; index < content.Glossary.Length; index++)
        {
            var term = content.Glossary[index];
            if (term.Term.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                term.Category.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                term.Definition.Contains(search, StringComparison.OrdinalIgnoreCase))
                termPicker.AddItem(term.Term, index);
        }
        termPicker.Disabled = termPicker.ItemCount == 0;
        if (termPicker.Disabled)
            termPicker.AddItem("No matching terms");
        termPicker.Select(0);
        ShowTerm();
    }

    private void ShowTerm()
    {
        if (termPicker.Disabled)
        {
            definition.Text = "";
            return;
        }
        var term = content.Glossary[termPicker.GetSelectedId()];
        definition.Text = $"{term.Category}\n\n{term.Definition}";
    }

    private void ShowEdition() => stories.Text = issuePicker.Disabled ? "The Herald publishes after the first turn." :
        string.Join("\n\n", campaign.World.Events!.Newspaper[issuePicker.GetSelectedId()].Entries.Select(content.FormatNews));
}
