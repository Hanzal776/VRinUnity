using TMPro;
using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    [Tooltip("Text, který zobrazuje skóre (TextMeshPro 3D nebo UI)")]
    public TMP_Text scoreText;

    public int Score { get; private set; }
    public int Shots { get; private set; }

    void Awake()
    {
        Instance = this;
        UpdateText();
    }

    public void RegisterShot() { Shots++; UpdateText(); }

    public void AddPoints(int points) { Score += points; UpdateText(); }

    public void ResetScore() { Score = 0; Shots = 0; UpdateText(); }

    void UpdateText()
    {
        if (scoreText != null)
            scoreText.text = $"Body: {Score}\nVýstřely: {Shots}";
    }
}
