using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

public static class SpeechPassageProvider
{
    public struct ScriptResult
    {
        public string text;
        public string source;
        public string customFilePath;
        public string customFileType;
        public int wordCount;
    }

    public struct TutorialGuide
    {
        public string title;
        public string body;
        public string startLabel;
    }

    private const int MinimumHardWords = 50;

    private static readonly Dictionary<string, string> EasyPassages = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        {
            GameFlowConfig.AuditoriumScene,
            "Good morning everyone. I am happy to speak in this auditorium. I will speak slowly and clearly today. Thank you for listening."
        },
        {
            GameFlowConfig.ClassroomScene,
            "Hello class. My name is Alex and I love learning. I will share one short idea today. Let us practice speaking with confidence."
        },
        {
            GameFlowConfig.ConferenceRoomScene,
            "Good afternoon team. This is a short project update. We finished the first task and started testing. Thank you for your support."
        }
    };

    private static readonly Dictionary<string, string> MediumPassages = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        {
            GameFlowConfig.AuditoriumScene,
            "Good morning students, welcome to our auditorium session today. We will practice speaking clearly, listening carefully, and responding with confidence. Please stand tall, breathe slowly, and deliver each sentence with focus. Respect your classmates, wait for your turn, and support every speaker."
        },
        {
            GameFlowConfig.ClassroomScene,
            "Today in our classroom, I will present a clear and organized report. First, I will explain the topic, then I will give examples that connect to daily life. I will avoid filler words, maintain eye contact, and keep my pace steady. At the end, I will summarize the key message in one strong closing line."
        },
        {
            GameFlowConfig.ConferenceRoomScene,
            "Good afternoon everyone, thank you for joining this conference briefing. Our team completed the planning phase, validated the risks, and prepared the implementation timeline. In this update, I will explain what has been finished, what is in progress, and what requires support. Please note the next milestone and be ready for questions after the presentation."
        }
    };

    private static readonly Dictionary<string, string> HardFallbackPassages = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        {
            GameFlowConfig.AuditoriumScene,
            "Public speaking in a large auditorium requires control, consistency, and confidence. A speaker should project a steady voice, pause with purpose, and move through ideas with logical transitions. Strong delivery includes clear pronunciation, reduced filler words, and deliberate pacing that helps the audience follow each point. At the same time, eye contact and posture communicate credibility. By combining verbal precision with confident nonverbal cues, a presenter can keep the audience engaged from introduction to conclusion."
        },
        {
            GameFlowConfig.ClassroomScene,
            "A strong classroom speech balances clarity, structure, and engagement. The speaker begins by introducing a focused topic and then builds each paragraph around a single main idea. Examples should be specific, relevant, and easy to follow. During delivery, steady breathing and controlled pacing improve intelligibility, while eye contact and posture support confidence. Avoiding filler words keeps the message concise and professional. A clear summary at the end helps classmates remember the central takeaway."
        },
        {
            GameFlowConfig.ConferenceRoomScene,
            "Professional presentations in a conference setting demand accurate content and disciplined delivery. Effective speakers define the objective early, explain progress in measurable terms, and identify risks with practical mitigation steps. They use concise language, clear articulation, and transitions that connect data to decisions. Nonverbal communication also matters: eye contact, posture, and measured gestures reinforce authority. When the message is structured and the delivery is controlled, teams can align quickly and act with confidence."
        }
    };

    private static readonly string PracticePassage =
        "Welcome to practice mode. Speak clearly at a calm pace. Avoid filler words like um and uh. Read every word from start to finish. Keep eye contact and stay confident while you speak.";

    public static ScriptResult ResolveForScene(string sceneName, int difficulty)
    {
        if (sceneName == GameFlowConfig.ClassroomPracticeScene)
        {
            string text = PracticePassage;
            return new ScriptResult
            {
                text = text,
                source = "practice-fixed",
                customFilePath = "",
                customFileType = "built-in",
                wordCount = CountWords(text)
            };
        }

        difficulty = GameFlowConfig.NormalizeDifficulty(difficulty);

        if (difficulty <= 0)
        {
            string text = ResolveFromMap(EasyPassages, sceneName, MediumPassages[GameFlowConfig.AuditoriumScene]);
            return new ScriptResult
            {
                text = text,
                source = "easy-default",
                customFilePath = "",
                customFileType = "built-in",
                wordCount = CountWords(text)
            };
        }

        if (difficulty == 1)
        {
            string text = ResolveFromMap(MediumPassages, sceneName, MediumPassages[GameFlowConfig.AuditoriumScene]);
            return new ScriptResult
            {
                text = text,
                source = "medium-default",
                customFilePath = "",
                customFileType = "built-in",
                wordCount = CountWords(text)
            };
        }

        if (TryLoadCustomHardPassage(out string customText, out string pathUsed))
        {
            return new ScriptResult
            {
                text = customText,
                source = "hard-custom-file:" + pathUsed,
                customFilePath = pathUsed,
                customFileType = GetFileTypeFromPath(pathUsed),
                wordCount = CountWords(customText)
            };
        }

        string fallbackText = ResolveFromMap(HardFallbackPassages, sceneName, HardFallbackPassages[GameFlowConfig.AuditoriumScene]);
        return new ScriptResult
        {
            text = fallbackText,
            source = "hard-fallback",
            customFilePath = "",
            customFileType = "built-in",
            wordCount = CountWords(fallbackText)
        };
    }

    public static TutorialGuide BuildTutorialGuide(string nextLevelScene, int difficulty)
    {
        if (string.Equals(nextLevelScene, GameFlowConfig.ClassroomPracticeScene, StringComparison.Ordinal))
        {
            return new TutorialGuide
            {
                title = "PRACTICE MODE",
                body =
                    "Practice goals:\n\n" +
                    "1) Speak clearly at a calm pace.\n" +
                    "2) Avoid filler words.\n" +
                    "3) Keep eye contact.\n" +
                    "4) Do not skip words.\n\n" +
                    "Session time: 5 minutes 30 seconds.\n\n" +
                    "Look at START PRACTICE when you are ready.",
                startLabel = "START PRACTICE"
            };
        }

        difficulty = GameFlowConfig.NormalizeDifficulty(difficulty);
        string difficultyLabel = difficulty == 0 ? "EASY" : difficulty == 1 ? "MEDIUM" : "HARD";
        string levelLabel = ToLevelDisplayName(nextLevelScene);

        if (difficulty == 2)
        {
            bool hasCustom = TryLoadCustomHardPassage(out _, out _);
            string statusLine = hasCustom
                ? "<b><color=#56D364>FILE STATUS: CUSTOM PASSAGE UPLOADED</color></b>"
                : "<b><color=#FF6B6B>FILE STATUS: NO VALID CUSTOM PASSAGE</color></b>";
            return new TutorialGuide
            {
                title = $"TUTORIAL - {difficultyLabel}",
                body =
                    $"Level: {levelLabel}\n\n" +
                    statusLine + "\n\n" +
                    "Hard mode uses your own passage file.\n" +
                    "Tap UPLOAD PASSAGE, choose a .txt or .pdf file, then press START GAME.\n\n" +
                    "You can also place hard_passage.txt or hard_passage.pdf in:\n" +
                    "Download/SpeakUpVR/\n\n" +
                    "Minimum length: 50 words.\n\n" +
                    "When ready, look at START GAME.",
                startLabel = "START GAME"
            };
        }

        return new TutorialGuide
        {
            title = $"TUTORIAL - {difficultyLabel}",
            body =
                $"Level: {levelLabel}\n\n" +
                "Read the script from start to finish.\n" +
                "Speak clearly and keep a steady pace.\n" +
                "Avoid filler words and focus on pronunciation.\n" +
                "Correct words will turn green and wrong words will turn red.\n\n" +
                "Look at START GAME when you are ready.",
            startLabel = "START GAME"
        };
    }

    public static bool TryLoadCustomHardPassage(out string normalizedText, out string pathUsed)
    {
        normalizedText = null;
        pathUsed = null;

        foreach (string path in GetCandidateHardPassagePaths())
        {
            if (string.IsNullOrWhiteSpace(path))
                continue;
            if (!File.Exists(path))
                continue;

            if (!TryReadPassageFile(path, out string raw, out string readError))
            {
                Debug.LogWarning("[SpeechPassageProvider] Failed to read hard passage file: " + path + " (" + readError + ")");
                continue;
            }

            string cleaned = NormalizePassage(raw);
            if (CountWords(cleaned) < MinimumHardWords)
            {
                Debug.LogWarning("[SpeechPassageProvider] Hard passage ignored (minimum " + MinimumHardWords + " words): " + path);
                continue;
            }

            normalizedText = cleaned;
            pathUsed = path;
            return true;
        }

        return false;
    }

    private static IEnumerable<string> GetCandidateHardPassagePaths()
    {
        string customPath = PlayerPrefs.GetString("SpeakUpVR_HardPassagePath", string.Empty);
        if (!string.IsNullOrWhiteSpace(customPath))
            yield return customPath.Trim();

        yield return Path.Combine(Application.persistentDataPath, "hard_passage.txt");
        yield return Path.Combine(Application.persistentDataPath, "hard_passage.pdf");
        yield return Path.Combine(Application.persistentDataPath, "hard_mode_passage.txt");
        yield return Path.Combine(Application.persistentDataPath, "hard_mode_passage.pdf");
        yield return Path.Combine(Application.persistentDataPath, "SpeakUpVR", "hard_passage.txt");
        yield return Path.Combine(Application.persistentDataPath, "SpeakUpVR", "hard_passage.pdf");
        yield return Path.Combine(Application.persistentDataPath, "SpeakUpVR", "hard_passage_uploaded.txt");
        yield return Path.Combine(Application.persistentDataPath, "SpeakUpVR", "hard_passage_uploaded.pdf");

#if UNITY_ANDROID && !UNITY_EDITOR
        yield return "/storage/emulated/0/Download/SpeakUpVR/hard_passage.txt";
        yield return "/storage/emulated/0/Download/SpeakUpVR/hard_passage.pdf";
        yield return "/sdcard/Download/SpeakUpVR/hard_passage.txt";
        yield return "/sdcard/Download/SpeakUpVR/hard_passage.pdf";
#else
        string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if (!string.IsNullOrWhiteSpace(docs))
        {
            yield return Path.Combine(docs, "SpeakUpVR", "hard_passage.txt");
            yield return Path.Combine(docs, "SpeakUpVR", "hard_passage.pdf");
        }
#endif
    }

    private static bool TryReadPassageFile(string path, out string text, out string error)
    {
        text = string.Empty;
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(path))
        {
            error = "Empty path.";
            return false;
        }

        try
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".pdf")
            {
                byte[] pdfBytes = File.ReadAllBytes(path);
                if (!TryExtractTextFromPdf(pdfBytes, out text))
                {
                    error = "Could not extract readable text from PDF. Use a text-based PDF or .txt file.";
                    return false;
                }
                return true;
            }

            text = File.ReadAllText(path);
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    private static bool TryExtractTextFromPdf(byte[] pdfBytes, out string text)
    {
        text = string.Empty;
        if (pdfBytes == null || pdfBytes.Length == 0)
            return false;

        // Lightweight PDF text extraction for common text-based PDFs.
        // If this fails, caller falls back to built-in hard passage.
        char[] rawChars = new char[pdfBytes.Length];
        for (int i = 0; i < pdfBytes.Length; i++)
            rawChars[i] = (char)pdfBytes[i];

        string raw = new string(rawChars);
        MatchCollection literalMatches = Regex.Matches(raw, "\\((?<t>(?:\\\\.|[^\\\\\\)])*)\\)\\s*Tj");
        MatchCollection arrayMatches = Regex.Matches(raw, "\\[(?<a>.*?)\\]\\s*TJ", RegexOptions.Singleline);

        StringBuilder sb = new StringBuilder(4096);
        for (int i = 0; i < literalMatches.Count; i++)
        {
            string token = literalMatches[i].Groups["t"].Value;
            string decoded = DecodePdfLiteral(token);
            if (!string.IsNullOrWhiteSpace(decoded))
                sb.Append(decoded).Append(' ');
        }

        for (int i = 0; i < arrayMatches.Count; i++)
        {
            string arrayRaw = arrayMatches[i].Groups["a"].Value;
            MatchCollection inner = Regex.Matches(arrayRaw, "\\((?<t>(?:\\\\.|[^\\\\\\)])*)\\)");
            for (int j = 0; j < inner.Count; j++)
            {
                string decoded = DecodePdfLiteral(inner[j].Groups["t"].Value);
                if (!string.IsNullOrWhiteSpace(decoded))
                    sb.Append(decoded).Append(' ');
            }
        }

        string candidate = NormalizePassage(sb.ToString());
        if (CountWords(candidate) >= 8)
        {
            text = candidate;
            return true;
        }

        return false;
    }

    private static string DecodePdfLiteral(string source)
    {
        if (string.IsNullOrEmpty(source))
            return string.Empty;

        StringBuilder sb = new StringBuilder(source.Length);
        for (int i = 0; i < source.Length; i++)
        {
            char c = source[i];
            if (c != '\\')
            {
                sb.Append(c);
                continue;
            }

            if (i + 1 >= source.Length)
                break;

            char n = source[++i];
            switch (n)
            {
                case 'n': sb.Append('\n'); break;
                case 'r': sb.Append('\r'); break;
                case 't': sb.Append('\t'); break;
                case 'b': sb.Append('\b'); break;
                case 'f': sb.Append('\f'); break;
                case '(':
                case ')':
                case '\\':
                    sb.Append(n);
                    break;
                default:
                    if (n >= '0' && n <= '7')
                    {
                        int oct = n - '0';
                        int octDigits = 0;
                        while (octDigits < 2 && i + 1 < source.Length && source[i + 1] >= '0' && source[i + 1] <= '7')
                        {
                            i++;
                            oct = oct * 8 + (source[i] - '0');
                            octDigits++;
                        }
                        sb.Append((char)oct);
                    }
                    else
                    {
                        sb.Append(n);
                    }
                    break;
            }
        }

        return sb.ToString();
    }

    private static string NormalizePassage(string source)
    {
        if (string.IsNullOrWhiteSpace(source))
            return string.Empty;

        string replaced = source.Replace("\r", " ").Replace("\n", " ");
        return Regex.Replace(replaced, "\\s+", " ").Trim();
    }

    private static int CountWords(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 0;

        string[] parts = text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length;
    }

    private static string GetFileTypeFromPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return "none";

        string ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext == ".pdf")
            return "pdf";
        if (ext == ".txt")
            return "txt";
        if (string.IsNullOrEmpty(ext))
            return "unknown";
        return ext.TrimStart('.');
    }

    private static string ResolveFromMap(Dictionary<string, string> map, string sceneName, string fallback)
    {
        if (map.TryGetValue(sceneName, out string value) && !string.IsNullOrWhiteSpace(value))
            return value;
        return fallback;
    }

    private static string ToLevelDisplayName(string sceneName)
    {
        if (sceneName == GameFlowConfig.AuditoriumScene) return "Auditorium";
        if (sceneName == GameFlowConfig.ClassroomScene) return "Classroom";
        if (sceneName == GameFlowConfig.ConferenceRoomScene) return "Conference Room";
        if (sceneName == GameFlowConfig.ClassroomPracticeScene) return "Practice";
        return "Auditorium";
    }
}
