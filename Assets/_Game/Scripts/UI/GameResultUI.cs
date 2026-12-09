using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class GameResultUI : MonoBehaviour
{
    [SerializeField] private GameObject panel = null;
    [SerializeField] private TMP_Text heading = null;
    [SerializeField] private TMP_Text details = null;
    private bool restarting;

    public void Show(CampGameState state, string reason, int days, int processed, int correct, CampManager camp)
    {
        heading.text = state == CampGameState.Victory ? "Victory" : "Defeat";
        details.text = $"{reason}\n\nDays completed  {days}\nSurvivors processed  {processed}\nCorrect decisions  {correct}\nFinal population  {camp.Population}\nRemaining funding  {camp.Funding}\nCamp stability  {camp.Stability}%\nVaccine research  {camp.Research}%";
        restarting = false;
        panel.SetActive(true);
    }

    public void Restart()
    {
        if (restarting || !panel.activeSelf)
            return;

        restarting = true;
        Scene scene = SceneManager.GetActiveScene();
        if (scene.buildIndex >= 0)
        {
            SceneManager.LoadSceneAsync(scene.buildIndex);
            return;
        }

#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
        restarting = false;
#endif
    }
}
