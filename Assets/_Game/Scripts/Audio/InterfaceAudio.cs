using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class InterfaceAudio : MonoBehaviour
{
    [SerializeField] private AudioLibrary library;
    [SerializeField] private AudioSource music;
    [SerializeField] private Button[] buttons;
    [SerializeField, Range(0f, 1f)] private float clickVolume = 0.42f;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.22f;

    // Let clicks finish across a scene load without carrying the outgoing music with them.
    private static AudioSource clickOutput;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetClickOutput() => clickOutput = null;

    private void OnEnable()
    {
        if (buttons == null)
            return;

        foreach (Button button in buttons)
            if (button != null)
                button.onClick.AddListener(Click);
    }

    private void OnDisable()
    {
        if (buttons == null)
            return;

        foreach (Button button in buttons)
            if (button != null)
                button.onClick.RemoveListener(Click);
    }

    private void Start()
    {
        if (music != null && library != null && library.menuMusic != null)
        {
            music.clip = library.menuMusic;
            music.loop = true;
            music.volume = 0f;
            music.Play();
        }
    }

    private void Update()
    {
        if (music != null && music.isPlaying)
            music.volume = Mathf.MoveTowards(music.volume, SceneTransitions.IsLoading ? 0f : musicVolume,
                Time.unscaledDeltaTime * (SceneTransitions.IsLoading ? 2f : 0.18f));
    }

    private void Click()
    {
        if (library == null || library.click == null)
            return;

        if (clickOutput == null)
        {
            var output = new GameObject("Interface Click Output");
            DontDestroyOnLoad(output);
            clickOutput = output.AddComponent<AudioSource>();
            clickOutput.playOnAwake = false;
        }

        clickOutput.outputAudioMixerGroup = library.ui;
        clickOutput.Stop();
        clickOutput.PlayOneShot(library.click, clickVolume);
    }
}
