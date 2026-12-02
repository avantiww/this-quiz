using System.Collections.Generic;

public partial class Answer
{
	public int AnswerID { get; set; }
	public string AnswerText { get; set; }
	public bool IsTrue { get; set; }
}

public partial class Question
{
	public int QuestionID { get; set; }
	public string QuestionText { get; set; }
	public List<Answer> Answers { get; set; }
}

public partial class Quiz
{
    public string QuizName { get; set; }
	public List<Question> Questions { get; set; }
}