using System;

[Serializable]
public class WordAttemptDto
{
    public string id;
    public string run_id;
    public string guest_id;
    public string scene_name;
    public int word_index;
    public string expected_word;
    public string outcome;
    public string decision_reason;
    public string created_at;
}
