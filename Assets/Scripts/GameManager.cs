using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public int player1Score = 0;
    public int player2Score = 0;
    [SerializeField] private int scoreToWin = 5;

    void Awake()
    {
        // Singleton pattern so any script can call GameManager.Instance
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void AddScore(int playerNumber)
    {
        if (playerNumber == 1)
        {
            player1Score++;
            Debug.Log("Player 1 score: " + player1Score);
            if (player1Score >= scoreToWin)
            {
                Debug.Log("Player 1 wins!");
                ReloadScene();
            }
            
        }
        else if (playerNumber == 2)
        {
            player2Score++;
            Debug.Log("Player 2 score: " + player2Score);
            if (player2Score >= scoreToWin)
            {
                Debug.Log("Player 2 wins!");
                ReloadScene();
            }
        }
    }

    void ReloadScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}