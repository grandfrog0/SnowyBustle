using UnityEngine;
using UnityEngine.SceneManagement;

public class BackToLobby : MonoBehaviour
{
    public void Back()
    {
        SceneManager.LoadScene(0);
    }
}
