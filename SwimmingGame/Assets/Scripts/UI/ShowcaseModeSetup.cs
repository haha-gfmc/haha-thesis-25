using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShowcaseModeSetup : MonoBehaviour
{
    public void Start()
    {
        if(PlayerPrefs.GetInt("overrideShowcaseMode")==1) ShowcaseMode(true);
    }
    public void ShowcaseMode(bool overriding=false)
    {
        PlayerPrefs.SetInt("showcaseMode", 1);
        ResetManager.reset=(PlayerPrefs.GetInt("showcaseMode")==1);
        if(!overriding) FindObjectOfType<LevelLoader>().LoadLevel();
        else FindObjectOfType<LevelLoader>().LoadLevelAdvanced("",0f);
        Menu menu=FindObjectOfType<Menu>();
        menu.active=false;
    }

    public void NormalMode()
    {
        PlayerPrefs.SetInt("showcaseMode", 0);
        ResetManager.reset=(PlayerPrefs.GetInt("showcaseMode")==1);
        FindObjectOfType<LevelLoader>().LoadLevel();
        Menu menu=FindObjectOfType<Menu>();
        menu.active=false;
    }
}
