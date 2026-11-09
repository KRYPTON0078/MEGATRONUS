var sb = new System.Text.StringBuilder();
int total = 0;
foreach (var c in Cypher.Study.QuizBank.Courses)
{
    sb.Append(c.code + "=" + c.questions.Count + " ");
    total += c.questions.Count;
}
sb.Append("TOTAL=" + total + " courses=" + Cypher.Study.QuizBank.Courses.Count);
return sb.ToString();
