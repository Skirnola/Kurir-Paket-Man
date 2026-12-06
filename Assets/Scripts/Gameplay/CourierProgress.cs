using UnityEngine;
public static class CourierProgress
{
    public static int HighScore => PlayerPrefs.GetInt("Boxman.HighScore",0);
    public static void Record(int score) { if(score>HighScore){PlayerPrefs.SetInt("Boxman.HighScore",score);PlayerPrefs.Save();} }
}
