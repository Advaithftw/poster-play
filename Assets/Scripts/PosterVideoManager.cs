using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

[System.Serializable]
public class PosterVideoPair
{
    public string posterName;
    public VideoClip videoClip;
}

public class PosterVideoManager : MonoBehaviour
{
    [Header("Prefab and References")]
    public GameObject videoPrefab;
    public List<PosterVideoPair> posterVideoPairs;

    private Dictionary<string, VideoClip> posterVideos = new Dictionary<string, VideoClip>();
    private ARTrackedImageManager trackedImageManager;

    // Track current playing video
    private VideoPlayer currentVideoPlayer = null;
    private string currentPoster = null;

    private void Awake()
    {
        trackedImageManager = FindObjectOfType<ARTrackedImageManager>();
    }

    private void OnEnable()
    {
        trackedImageManager.trackedImagesChanged += OnTrackedImagesChanged;

        // Build lookup dictionary
        posterVideos.Clear();
        foreach (var pair in posterVideoPairs)
        {
            if (!posterVideos.ContainsKey(pair.posterName))
            {
                posterVideos.Add(pair.posterName, pair.videoClip);
                Debug.Log($"🎬 Added mapping: {pair.posterName} → {pair.videoClip.name}");
            }
        }
    }

    private void OnDisable()
    {
        trackedImageManager.trackedImagesChanged -= OnTrackedImagesChanged;
    }

    private void OnTrackedImagesChanged(ARTrackedImagesChangedEventArgs eventArgs)
    {
        foreach (var added in eventArgs.added)
            HandleTrackedImage(added);

        foreach (var updated in eventArgs.updated)
            HandleTrackedImage(updated);

        foreach (var removed in eventArgs.removed)
        {
            string name = removed.referenceImage.name;
            Debug.Log($"❌ Lost tracking for {name}");

            var videoObj = removed.transform.Find("VideoPlayback(Clone)");
            if (videoObj != null)
            {
                var player = videoObj.GetComponent<VideoPlayer>();
                if (player != null && player.isPlaying)
                {
                    player.Pause();
                    Debug.Log($"⏸️ Paused video for {name}");
                }
            }
        }
    }

    private void HandleTrackedImage(ARTrackedImage trackedImage)
    {
        string imageName = trackedImage.referenceImage.name;
        Debug.Log($"📸 Tracked image detected: {imageName}");

        // Stop previously playing trailer if a new one starts
        if (currentVideoPlayer != null && currentPoster != imageName)
        {
            Debug.Log($"🛑 Stopping previous trailer ({currentPoster}) to play {imageName}");
            currentVideoPlayer.Stop();
            currentVideoPlayer = null;
        }

        if (posterVideos.TryGetValue(imageName, out VideoClip videoClip))
        {
            Transform existing = trackedImage.transform.Find("VideoPlayback(Clone)");
            if (existing != null)
            {
                Debug.Log($"🔁 Video object already exists for {imageName}");
                var existingPlayer = existing.GetComponent<VideoPlayer>();
                if (existingPlayer != null && !existingPlayer.isPlaying)
                    existingPlayer.Play();
                return;
            }

            // Instantiate prefab
            GameObject videoObject = Instantiate(videoPrefab, trackedImage.transform);
            videoObject.name = "VideoPlayback(Clone)";
            videoObject.transform.localPosition = Vector3.zero;

            var videoPlayer = videoObject.GetComponent<VideoPlayer>();
            if (videoPlayer == null)
            {
                Debug.LogError("🚫 No VideoPlayer component found on videoPrefab!");
                return;
            }

            videoPlayer.enabled = true;
            videoPlayer.clip = videoClip;
            videoPlayer.isLooping = true;

            var meshRenderer = videoObject.GetComponent<MeshRenderer>();
            if (meshRenderer != null)
                meshRenderer.enabled = true;

            videoPlayer.Play();

            currentVideoPlayer = videoPlayer;
            currentPoster = imageName;

            Debug.Log($"▶️ Playing trailer for {imageName}");
        }
        else
        {
            Debug.LogWarning($"⚠️ No video mapped for {imageName}!");
        }
    }
}
