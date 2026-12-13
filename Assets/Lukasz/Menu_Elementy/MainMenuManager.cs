using UnityEngine;

public class MainMenuManager : MonoBehaviour
{
    public void StartGame() => OceanRun.NewGame();

    public void OpenOptions()
    {
        Debug.Log("Opening options");
    }

    public void QuitGame() => Application.Quit();
}
