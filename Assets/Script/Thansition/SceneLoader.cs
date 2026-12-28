using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    public GameSceneSO firstLoaderScene;
    public Transform playerTransform;
    public Vector3 firstPosition;

    private GameSceneSO currentLoadedScene;
    private GameSceneSO sceneToLoad;
    private Vector3 positionToGo;
    private bool fadeScreen;
    private bool isLoading = false;
    public float fadeDuration = 1f; //渐入渐出等候时间
    [Header("事件监听")]
    public SceneLoadEventSO loadEventSO;

    [Header("广播")]
    public VoidEventSO afterSceneLoadedEvent;
    public FadeEventSO fadeEvent;

    private void Awake()
    {
        //Addressables.LoadSceneAsync(firstLoaderScene.sceneReference, LoadSceneMode.Additive);
        //currentLoadedScene = firstLoaderScene;
        //currentLoadedScene.sceneReference.LoadSceneAsync(LoadSceneMode.Additive);
    }

    void Start()
    {
        NewGame();
    }

    private void OnEnable()
    {
        loadEventSO.LoadRequsetEvent += OnLoadRequestEvent;
    }

    private void OnDisable()
    {
        loadEventSO.LoadRequsetEvent -= OnLoadRequestEvent;
    }

    private void NewGame()
    {
        sceneToLoad = firstLoaderScene;
        OnLoadRequestEvent(sceneToLoad, firstPosition, true);
    }

    /// <summary>
    /// 场景加载请求事件
    /// </summary>
    /// <param name="locationToLoad"></param>
    /// <param name="positionToGo"></param>
    /// <param name="fadeScreen"></param>
    private void OnLoadRequestEvent(GameSceneSO locationToLoad, Vector3 positionToGo, bool fadeScreen)
    {
        if (isLoading)
        {
            return;
        }
        isLoading = true;
        sceneToLoad = locationToLoad;
        this.positionToGo = positionToGo;
        this.fadeScreen = fadeScreen;

        //Debug.Log($"SceneLoader: OnLoadRequestEvent called with locationToLoad={locationToLoad.name}, positionToGo={positionToGo}, fadeScreen={fadeScreen}");
        if (currentLoadedScene != null)
        {
            StartCoroutine(UnLoadPreviousScene());
        }
        else
        {
            LoadNewScene();
        }
     
    }

    private IEnumerator UnLoadPreviousScene()
    {
        if (fadeScreen)
        {
            //变黑
            fadeEvent.FadeIn(fadeDuration);
        }
        yield return new WaitForSeconds(fadeDuration);
        //卸载场景
        yield return currentLoadedScene.sceneReference.UnLoadScene();
        LoadNewScene();
    }

    private void LoadNewScene()
    {
       var loadingOption = sceneToLoad.sceneReference.LoadSceneAsync(LoadSceneMode.Additive, true);
        loadingOption.Completed += OnLoadCompleted;
    }
    /// <summary>
    /// 场景加载结束后
    /// </summary>
    /// <param name="handle"></param>
    private void OnLoadCompleted(AsyncOperationHandle<SceneInstance> handle)
    {
        currentLoadedScene = sceneToLoad;

        playerTransform.position = positionToGo;
        if (fadeScreen)
        {
            //TODO: 
            fadeEvent.FadeOut(fadeDuration);
        }
        isLoading = false;

        //告诉所有场景加载完成了
        afterSceneLoadedEvent.RaiseEvent();
    }
}
