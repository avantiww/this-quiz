using Godot;
using System.Text.Json;
using System.Collections.Generic;

public partial class QuizManager : Node
{
	[Export] public string QuizzesFolder = "res://Data/Quizzes/";

	public static QuizManager Instance { get; private set; }

	public override void _EnterTree()
	{
		Instance = this;
	}

	public Quiz LoadQuizByName(string quizName)
	{
		string fullPath = $"{QuizzesFolder}{quizName}.json";

		if (!FileAccess.FileExists(fullPath))
		{
			GD.PrintErr($"Квиз с названием '{quizName}' не найден по пути: {fullPath}");
			return null;
		}

		using var file = FileAccess.Open(fullPath, FileAccess.ModeFlags.Read);
		string jsonContent = file.GetAsText();

		var options = new JsonSerializerOptions
		{
			PropertyNameCaseInsensitive = true
		};

		return JsonSerializer.Deserialize<Quiz>(jsonContent, options);
	}

	public List<string> GetAllQuizNames()
	{
		var quizNames = new List<string>();

		using var dir = DirAccess.Open(QuizzesFolder);
		
		if (dir == null)
		{
			GD.PrintErr($"Не удалось открыть папку с тестами: {QuizzesFolder}");
			return quizNames;
		}

		dir.ListDirBegin();
		string fileName = dir.GetNext();

		while (!string.IsNullOrEmpty(fileName))
		{
			if (!dir.CurrentIsDir() && fileName.EndsWith(".json"))
			{
				string cleanName = fileName.GetBaseName();
				quizNames.Add(cleanName);
			}

			fileName = dir.GetNext();
		}

		dir.ListDirEnd();
		return quizNames;
	}
}
