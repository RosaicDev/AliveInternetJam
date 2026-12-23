using Godot;
using Godot.Collections;
using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace DialogueManagerRuntime;

public partial class DialogueBalloon : CanvasLayer
{
	[Export] private RichTextLabel _chatEntry;
	[Export] private Button _quickChatButton;
	[Export] private PanelContainer _quickChat;
	[Export] private VBoxContainer _quickChatList;

	public event Action<string> QuickReplySent;

	private Resource _dialogueResource;
	private Array<Variant> _gameStates;
	private Array<DialogueResponse> _responses;

	public override void _Ready()
	{
		_chatEntry.ScrollFollowing = true;
		_quickChatButton.Pressed += () => _quickChat.Visible = !_quickChat.Visible;

		foreach (Button button in _quickChatList.GetChildren().OfType<Button>())
		{
			button.Pressed += () =>
			{
				SendMessage("Player", button.Text);
				QuickReplySent?.Invoke(GetReplyKey(button));
			};
		}
	}

	public override void _ExitTree()
	{
		EndDialogue();
	}

	public void Start(Resource dialogueResource, string label = "", Array<Variant> extraGameStates = null)
	{
		if (_dialogueResource != null || !IsInstanceValid(dialogueResource)) return;

		_dialogueResource = dialogueResource;
		_gameStates = new Array<Variant> { this } + (extraGameStates ?? []);
		Next(label);
	}

	private async void Next(string nextId)
	{
		Array<Variant> gameStates = _gameStates;
		try
		{
			while (gameStates == _gameStates)
			{
				DialogueLine line = await DialogueManager.GetNextDialogueLine(
					_dialogueResource, nextId, gameStates, MutationBehaviour.Wait);
				if (gameStates != _gameStates || line == null) break;

				await ShowMessage(line);
				foreach (DialogueLine concurrentLine in line.ConcurrentLines)
				{
					if (gameStates != _gameStates) return;
					await ShowMessage(concurrentLine);
				}

				if (gameStates != _gameStates) return;
				if (line.Responses.Count > 0)
				{
					_responses = line.Responses;
					if (!_quickChatList.GetChildren().OfType<Button>().Any(CanReply))
					{
						GD.PushWarning($"No QuickChat button matches an allowed response on line {line.Id}.");
						break;
					}

					QuickReplySent += _onQuickReplySent;
					return;
				}

				if (!string.IsNullOrEmpty(line.Time))
					await WaitBetweenLines(line);

				nextId = line.NextId;
			}
		}
		catch (Exception exception)
		{
			GD.PushError(exception.ToString());
		}

		if (gameStates == _gameStates)
			EndDialogue();
	}

	private static string GetReplyKey(Button button)
	{
		return button.GetMeta("reply", button.Text).AsString().Trim();
	}

	private bool CanReply(Button button)
	{
		return !button.Disabled && FindResponse(GetReplyKey(button)) != null;
	}

	private DialogueResponse FindResponse(string reply)
	{
		foreach (DialogueResponse response in _responses)
		{
			if (!response.IsAllowed) continue;
			string key = response.GetTagValue("reply");
			if (string.IsNullOrEmpty(key)) key = response.Text;
			if (string.Equals(key.Trim(), reply, StringComparison.OrdinalIgnoreCase))
				return response;
		}
		return null;
	}

	private void _onQuickReplySent(string reply)
	{
		DialogueResponse response = FindResponse(reply);
		if (response == null) return;

		QuickReplySent -= _onQuickReplySent;
		_responses = null;
		Next(response.NextId);
	}

	private async Task ShowMessage(DialogueLine line)
	{
		Array<Variant> gameStates = _gameStates;
		int start = string.IsNullOrEmpty(line.Text)
			? _chatEntry.GetTotalCharacterCount()
			: SendMessage(line.Character, line.Text);

		foreach (Godot.Collections.Array mutation in line.InlineMutations)
		{
			_chatEntry.VisibleCharacters = start + mutation[0].AsInt32();
			await DialogueManager.Mutate(mutation[1].AsGodotDictionary(), line.ExtraGameStates, true);
			if (gameStates != _gameStates) return;
			_chatEntry.VisibleCharacters = -1;
		}
	}

	private static async Task WaitBetweenLines(DialogueLine line)
	{
		if (!double.TryParse(line.Time, NumberStyles.Float, CultureInfo.InvariantCulture, out double seconds))
			seconds = line.Text.Length * 0.02;

		if (seconds <= 0) return;
		using DMMutationBatch batch = DialogueManager.StartMutationBatch();
		await batch.WaitForSeconds(seconds);
	}

	private int SendMessage(string playerName, string message)
	{
		if (!string.IsNullOrEmpty(playerName))
			_chatEntry.AppendText($"[color=yellow]{playerName}: [/color]");

		int start = _chatEntry.GetTotalCharacterCount();
		_chatEntry.AppendText(message + "\n");
		return start;
	}

	private void EndDialogue()
	{
		QuickReplySent -= _onQuickReplySent;
		_responses = null;
		_dialogueResource = null;
		_gameStates = null;
		if (IsInstanceValid(_chatEntry))
			_chatEntry.VisibleCharacters = -1;
	}
}
