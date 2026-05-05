using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Linq;

public partial class CardVisualizer : GraphEdit
{
	private FileDialog _fileDialog;
	[Export] public float ScrollSpeed = 800f;

	private readonly Dictionary<string, int> _tierWeights = new Dictionary<string, int>
	{
		{ "Ancient", 0 }, { "Skill", 1 }, { "Common", 2 }, { "Rare", 3 }, { "Mythical", 4 }, { "Immortal", 5 }
	};

	private readonly Dictionary<string, Color> _tierColors = new Dictionary<string, Color>
	{
		{ "Ancient", Colors.DarkRed }, { "Skill", Colors.DeepSkyBlue }, { "Common", Colors.DimGray },
		{ "Rare", Colors.MediumPurple }, { "Mythical", Colors.OrangeRed }, { "Immortal", Colors.Gold }
	};

	public override void _Ready()
	{
		DisplayServer.WindowSetMode(DisplayServer.WindowMode.ExclusiveFullscreen);
		SetAnchorsPreset(LayoutPreset.FullRect);

		_fileDialog = GetNode<FileDialog>("FileDialog");
		_fileDialog.FileSelected += OnFileSelected;
		_fileDialog.PopupCentered(new Vector2I(800, 600));
	}

	public override void _Process(double delta)
	{
		Vector2 inputDir = Vector2.Zero;
		if (Input.IsKeyPressed(Key.W)) inputDir.Y -= 1;
		if (Input.IsKeyPressed(Key.S)) inputDir.Y += 1;
		if (Input.IsKeyPressed(Key.A)) inputDir.X -= 1;
		if (Input.IsKeyPressed(Key.D)) inputDir.X += 1;

		if (inputDir != Vector2.Zero)
			ScrollOffset += inputDir.Normalized() * ScrollSpeed * (float)delta / Zoom;

		if (Input.IsKeyPressed(Key.Escape)) GetTree().Quit();
	}

	private void OnFileSelected(string path)
	{
		ClearGraph();
		LoadAndGenerate(path);
	}

	private void ClearGraph() {
		ClearConnections();
		foreach (Node child in GetChildren()) if (child is GraphNode) child.QueueFree();
	}

	private void LoadAndGenerate(string path)
	{
		if (!File.Exists(path)) return;
		try {
			var data = JsonSerializer.Deserialize<CardData>(File.ReadAllText(path), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
			var spawnedNodes = new Dictionary<string, GraphNode>();
			var horizontalCounters = new Dictionary<string, int>();

			foreach (var card in data.Cards)
			{
				var node = new GraphNode { Title = $"{card.Name} ({card.Id})", Name = card.Id };
				node.SelfModulate = _tierColors.GetValueOrDefault(card.Tier, Colors.White);
				
				// --- КОНТЕЙНЕР СОДЕРЖИМОГО ---
				var vBox = new VBoxContainer();

				// 1. Атрибут
				var headerHBox = new HBoxContainer();
				var iconRect = new TextureRect { CustomMinimumSize = new Vector2(32, 32), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize };
				string iconPath = $"res://Icons/{card.Attribute}.png";
				if (Godot.FileAccess.FileExists(iconPath)) iconRect.Texture = GD.Load<Texture2D>(iconPath);
				
				headerHBox.AddChild(iconRect);
				headerHBox.AddChild(new Label { Text = $"[{card.Attribute}]", SelfModulate = Colors.Yellow });
				vBox.AddChild(headerHBox);

				// 2. Свойства
				vBox.AddChild(new Label { Text = card.Properties, Modulate = Colors.SpringGreen });

				// 3. Эффект
				if (!string.IsNullOrEmpty(card.Effect)) {
					vBox.AddChild(new HSeparator());
					vBox.AddChild(new Label { Text = $"ЭФФЕКТ: {card.Effect}", AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(250, 0) });
				}

				// 4. Описание
				vBox.AddChild(new HSeparator());
				var desc = new Label { Text = card.Description, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(250, 0), Modulate = Colors.LightGray };
				vBox.AddChild(desc);

				node.AddChild(vBox);
				node.SetSlot(0, card.Tier == "Immortal", 0, Colors.White, card.Tier != "Immortal" && card.Tier != "Ancient", 0, Colors.White);

				int tierY = _tierWeights.GetValueOrDefault(card.Tier, 0);
				if (!horizontalCounters.ContainsKey(card.Tier)) horizontalCounters[card.Tier] = 0;
				node.PositionOffset = new Vector2(horizontalCounters[card.Tier] * 450, tierY * -600);
				
				AddChild(node);
				spawnedNodes[card.Id] = node;
				horizontalCounters[card.Tier]++;
			}

			foreach (var card in data.Cards.Where(c => c.Recipe != null))
				foreach (var inputId in card.Recipe)
					if (spawnedNodes.ContainsKey(inputId)) ConnectNode(inputId, 0, card.Id, 0);
		}
		catch (Exception e) { GD.PrintErr($"Ошибка: {e.Message}"); }
	}
}

public class CardData { public List<Card> Cards { get; set; } }
public class Card {
	public string Id { get; set; }
	public string Name { get; set; }
	public string Tier { get; set; }
	public string Attribute { get; set; }
	public string Properties { get; set; }
	public string Effect { get; set; }
	public string Description { get; set; }
	public List<string> Recipe { get; set; }
}
