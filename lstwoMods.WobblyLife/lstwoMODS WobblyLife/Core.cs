using UnityEngine;
using System.Collections.Generic;
using lstwoMODS_WobblyLife.UI.TabMenus;
using System.Reflection;
using System.Collections;
using System;
using lstwoMODS_WobblyLife.CustomItems;
using System.Linq;
using HawkNetworking;
using lstwoMODS_WobblyLife.Hacks.JobManager;
using lstwoMODS_Core.UI.TabMenus;
using Steamworks;
using UnityEngine.SceneManagement;
using MelonLoader;

[assembly: MelonInfo(typeof(lstwoMODS_WobblyLife.Core), "lstwoMods.WobblyLife", "1.0.0", "pietr", null)]
[assembly: MelonGame("RubberBandGames", "Wobbly Life")]
namespace lstwoMODS_WobblyLife;

public class Core : MelonMod
{
    // QUICK ACCESS
    public const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        
    public static AssetBundle AssetBundle { get; private set; }

    // INSTANCES
    public static Core Instance { get; private set; }

    // TABS
    public static PlayerBasedHacksTab PlayerHacksTab { get; private set; }
    public static PlayerBasedHacksTab VehicleHacksTab { get; private set; }
    public static HacksTab ServerHacksTab { get; private set; }
    public static HacksTab ClientHacksTab { get; private set; }
    public static HacksTab SaveHacksTab { get; private set; }
    public static HacksTab ExtraHacksTab { get; private set; }
    public static PropSpawnerTab PropSpawnerTab { get; private set; }
    public static CustomItemsTab CustomItemsTab { get; private set; }

    public static List<CustomItemPack> CustomItemPacks { get; private set; } = new();

    public override void OnInitializeMelon()
    {
        base.OnInitializeMelon();
        Instance = this;

        GameInstance.onAssignedPlayerCharacter += (character) =>
        {
            if(!HawkNetworkManager.DefaultInstance.IsOffline())
            {
                lstwoMODS_Core.Core._StartCoroutine(NameEasterEggThingy(character));
            }
        };

        GameInstance.onSceneLoaded += (scene) =>
        {
            if (scene != LoadScene.MainMenu || lstwoMODS_Core.Core.UiBase == null)
            {
                return;
            }
                
            lstwoMODS_Core.Core.UiBase.Enabled = false;
        };

        SceneManager.sceneLoaded += (scene, loadMode) =>
        {
            if (scene.name is "MainMenu" or "LoadingScene" && loadMode != LoadSceneMode.Single)
            {
                return;
            }
                
            try
            {
                if (SteamClient.IsValid && !string.IsNullOrEmpty(SteamClient.SteamId.ToString()) &&
                    SteamClient.AppId == 1211020)
                {
                    return;
                }

                var obj = AssetBundle.LoadAsset<GameObject>("PiracyScreenCanvas");
                var newObj = Behaviour.Instantiate(obj);
                Behaviour.DontDestroyOnLoad(newObj);

                lstwoMODS_Core.Core._StartCoroutine(PiracyScreenRoutine());
            }
            catch (Exception ex)
            {
                Debug.LogError(ex);
                var obj = AssetBundle.LoadAsset<GameObject>("PiracyScreenCanvas");
                var newObj = Behaviour.Instantiate(obj);
                Behaviour.DontDestroyOnLoad(newObj);
            }
        };

        lstwoMODS_Core.Core.OnUIToggle += (toggle) =>
        {
            var localPlayers = GameInstance.Instance.GetLocalPlayerControllers();

            foreach (var inputManager in localPlayers.Select(localPlayer => localPlayer.GetPlayerControllerInputManager()))
            {
                if (toggle)
                {
                    inputManager.DisableGameplayCameraInput(this);
                    inputManager.DisableGameplayInput(this);
                    inputManager.DisableInteratorInput(this);
                    inputManager.DisablePlayerTransformInput(this);
                    inputManager.DisableUIInput(this);

                    return;
                }
                
                inputManager.EnableGameplayCameraInput(this);
                inputManager.EnableGameplayInput(this);
                inputManager.EnableInteratorInput(this);
                inputManager.EnablePlayerTransformInput(this);
                inputManager.EnableUIInput(this);
            }
        };

        lstwoMODS_Core.Core.UIConditions.Add(() => GameInstance.InstanceExists && GameInstance.Instance.GetGamemode());

        AssetBundle = AssetUtils.LoadFromEmbeddedResources("lstwoMODS_WobblyLife.Resources.lstwomods.wobblylife.bundle");

        PlayerHacksTab = new(AssetBundle.LoadAsset<Sprite>("PlayerModsIcon"), "Player Mods");
        VehicleHacksTab = new(AssetBundle.LoadAsset<Sprite>("VehicleModsIcon"), "Vehicle Mods");
        ServerHacksTab = new(AssetBundle.LoadAsset<Sprite>("ServerModsIcon"), "Server Mods");
        ClientHacksTab = new(AssetBundle.LoadAsset<Sprite>("ClientModsIcon"), "Client Mods");
        SaveHacksTab = new(AssetBundle.LoadAsset<Sprite>("SaveModsIcon"), "Save File Mods");
        ExtraHacksTab = new(AssetBundle.LoadAsset<Sprite>("ExtraModsIcon"), "Extra Mods");
        PropSpawnerTab = new(AssetBundle.LoadAsset<Sprite>("PropSpawnerIcon"));
        CustomItemsTab = new(AssetBundle.LoadAsset<Sprite>("CustomItemsIcon"));

        LoggerInstance.Msg($"Plugin {GetType().FullName} is loaded!");
    }

    private void Start()
    {
        InitMods();
    }

    private static IEnumerator NameEasterEggThingy(PlayerCharacter character)
    {
        yield return null;
        var component = character.gameObject.GetComponentInChildren<CharacterNameTag>().gameObject.AddComponent<NameEasterEgg>();
        component.playerParent = character.GetPlayerController();
    }

    public static void InitMods()
    {
        lstwoMODS_Core.Core._StartCoroutine(CustomItemsTab.InitCustomItems());
        WobblyServerUtilCompat.Init();

        InitChildClasses<BaseJobManager>();
    }

    public static void InitChildClasses<T>()
    {
        var assemblies = AppDomain.CurrentDomain.GetAssemblies();
        var types = new List<Type>();

        foreach (var assembly in assemblies)
        {
            try
            {
                types.AddRange(assembly.GetTypes());
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Error getting types from assembly '{assembly.FullName}': {ex.Message} {ex.StackTrace}");
            }
        }

        foreach (var type in types)
        {
            try
            {
                if (type.IsSubclassOf(typeof(T)) && !type.IsAbstract)
                {
                    Activator.CreateInstance(type);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Error evaluating / initializing type '{type.FullName}': {ex.Message} {ex.StackTrace}");
            }
        }
    }

    public static IEnumerator PiracyScreenRoutine()
    {
        yield return new WaitForSecondsRealtime(5f);
        Application.Quit();
    }
}