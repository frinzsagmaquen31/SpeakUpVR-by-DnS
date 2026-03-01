using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public static class SupabaseQueries
{
    public static IEnumerator FetchMyStatistics(
        string projectUrl,
        string apiKey,
        string guestId,
        Action<string> onSuccess,
        Action<long, string, string> onError,
        string tableName = "run_results")
    {
        string baseUrl = (projectUrl ?? "").Trim().TrimEnd('/');
        string safeGuest = UnityWebRequest.EscapeURL(guestId ?? "");
        string safeTable = string.IsNullOrWhiteSpace(tableName) ? "run_results" : tableName.Trim();

        string url = baseUrl +
                     "/rest/v1/" + safeTable +
                     "?select=id,guest_id,scene_name,mode_name,difficulty,accuracy_percent,duration_seconds,passage_source,passage_file_type,passage_word_count,completed_at" +
                     "&guest_id=eq." + safeGuest +
                     "&order=completed_at.desc&limit=100";

        using (UnityWebRequest req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbGET))
        {
            req.downloadHandler = new DownloadHandlerBuffer();
            req.timeout = 20;
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("apikey", apiKey ?? "");
            req.SetRequestHeader("x-guest-id", guestId ?? "");

            if (!string.IsNullOrWhiteSpace(apiKey) &&
                apiKey.TrimStart().StartsWith("eyJ", StringComparison.Ordinal))
            {
                req.SetRequestHeader("Authorization", "Bearer " + apiKey.Trim());
            }

            yield return req.SendWebRequest();

#if UNITY_2020_2_OR_NEWER
            bool ok = req.result == UnityWebRequest.Result.Success;
#else
            bool ok = !req.isNetworkError && !req.isHttpError;
#endif

            if (ok)
            {
                onSuccess?.Invoke(req.downloadHandler.text);
            }
            else
            {
                string body = req.downloadHandler != null ? req.downloadHandler.text : "";
                onError?.Invoke(req.responseCode, req.error ?? "Request failed", body ?? "");
            }
        }
    }
}
