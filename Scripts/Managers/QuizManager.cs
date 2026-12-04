using Godot;
using System.Collections.Generic;
using System.Text.Json;
using System.IO;

public partial class QuizManager : Node
{
	public static QuizManager Instance { get; private set; }

	public string QuizzesFolder;

	private readonly JsonSerializerOptions _jsonOptions = new()
	{
		PropertyNameCaseInsensitive = true
	};

    public override void _Ready()
    {
        QuizzesFolder = GetQuizzesDirectory();
    }

	private string GetQuizzesDirectory()
	{
    	if (OS.HasFeature("editor"))
        {
            return ProjectSettings.GlobalizePath("res://Quizzes");
        }
        else
        {
            string exeDir = Path.GetDirectoryName(OS.GetExecutablePath())!;
            return Path.Combine(exeDir, "Quizzes");
        }
	}


	public override void _EnterTree()
	{
		Instance = this;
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
				string fullPath = QuizzesFolder.PathJoin(fileName);
				Quiz quiz = LoadQuizFromFile(fullPath);

				if (quiz != null && !string.IsNullOrWhiteSpace(quiz.QuizName))
				{
					quizNames.Add(quiz.QuizName);
				}
			}

			fileName = dir.GetNext();
		}

		dir.ListDirEnd();
		return quizNames;
	}

	public Quiz LoadQuizByName(string targetQuizName)
	{
		using var dir = DirAccess.Open(QuizzesFolder);
		if (dir == null)
		{
			GD.PrintErr($"Не удалось открыть папку с тестами: {QuizzesFolder}");
			return null;
		}

		dir.ListDirBegin();
		string fileName = dir.GetNext();

		while (!string.IsNullOrEmpty(fileName))
		{
			if (!dir.CurrentIsDir() && fileName.EndsWith(".json"))
			{
				string fullPath = QuizzesFolder.PathJoin(fileName);
				Quiz quiz = LoadQuizFromFile(fullPath);

				if (quiz != null && quiz.QuizName == targetQuizName)
				{
					dir.ListDirEnd();
					return quiz;
				}
			}

			fileName = dir.GetNext();
		}

		dir.ListDirEnd();
		GD.PrintErr($"Квиз с названием '{targetQuizName}' не найден ни в одном файле.");
		return null;
	}

	private Quiz LoadQuizFromFile(string fullPath)
	{
		if (!Godot.FileAccess.FileExists(fullPath))
			return null;

		using var file = Godot.FileAccess.Open(fullPath, Godot.FileAccess.ModeFlags.Read);
		string jsonContent = file.GetAsText();

		try
		{
			return JsonSerializer.Deserialize<Quiz>(jsonContent, _jsonOptions);
		}
		catch (System.Exception ex)
		{
			GD.PrintErr($"Ошибка чтения JSON в файле {fullPath}: {ex.Message}");
			return null;
		}
	}
}
