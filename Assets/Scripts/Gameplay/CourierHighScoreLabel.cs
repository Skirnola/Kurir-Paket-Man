using UnityEngine;
using TMPro;
[ExecuteAlways]
public sealed class CourierHighScoreLabel : MonoBehaviour
{
    private void Update(){var label=GetComponent<TextMeshProUGUI>();var text="High Score:\n"+CourierProgress.HighScore;if(label.text!=text)label.text=text;}
}
