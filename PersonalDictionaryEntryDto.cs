using System;

[Serializable]
public class PersonalDictionaryEntryDto
{
    public string id;
    public string guest_id;
    public string word;
    public string scene_name;
    public string note;
    public int difficulty_score;
    public bool bookmarked;
    public string created_at;
    public string updated_at;
}

