using TMPro;
using UnityEngine;

public class ScoreUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI player1ScoreText;
    [SerializeField] private TextMeshProUGUI player2ScoreText;

    private void Update()
    {
        player1ScoreText.text = "Player 1: " + GameManager.Instance.player1Score;
        player2ScoreText.text = "Player 2: " + GameManager.Instance.player2Score;
    }
}