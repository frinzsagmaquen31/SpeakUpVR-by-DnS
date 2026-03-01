using System;

[Serializable]
public class RunResultDto
{
    public string id;
    public string guest_id;
    public string scene_name;
    public string mode_name;
    public int difficulty;
    public int total_words;
    public int correct_commits;
    public int wrong_commits;
    public int attempts;
    public float accuracy_percent;
    public int first_try_words;
    public float first_try_percent;
    public bool pass;
    public float duration_seconds;
    public string passage_source;
    public string passage_file_name;
    public string passage_file_type;
    public int passage_word_count;
    public string completed_at;
}
