using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace FrutigerBadminton
{
    /// <summary>Runs local singles and doubles practice rallies using generated characters and controller-first input.</summary>
    public sealed class AeroRallyController : MonoBehaviour
    {
        const float GroundY = -.72f;
        const float CourtHalfWidth = 3.05f;
        const float SinglesHalfWidth = 2.59f;
        const float CourtHalfLength = 6.7f;
        const float NetHeight = 1.56f;
        const float Gravity = 9.81f;
        const float ServeExtraArcHeight = .55f;
        const int UpgradeScoreInterval = 3;
        const int MaxUpgradeLevel = 5;
        const float CameraShakeDuration = .18f;
        const float ShotInputBufferDuration = .6f;
        const float RelaxedShotInputBufferDuration = .7f;
        const float RelaxedHitReachBonus = .35f;
        const float MusicCrossfadeDuration = 60f / 112f * 8f;
        const float MenuStickDeadzone = .4f;
        const float MenuRepeatDelay = .34f;
        const float MenuRepeatInterval = .12f;
        const float DefaultMusicVolume = .32f;
        const float DefaultSfxVolume = .9f;
        const string MusicVolumePreference = "Frutiger.MusicVolume";
        const string SfxVolumePreference = "Frutiger.SfxVolume";
        static readonly int[] MatchPointTargets = { 11, 15, 21 };
        static readonly Rect ControlsPanelRect = new Rect(16f, 16f, 320f, 360f);
        static readonly Rect CompactControlsPanelRect = new Rect(16f, 16f, 300f, 138f);
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        static readonly string[] UpgradeNames =
        {
            "Aero Laces", "Extended Sweet Spot", "Partner Drills", "Turbo Dash", "Shuttle Sense", "Prism Strings"
        };
        static readonly string[] UpgradeShortNames = { "LACES", "REACH", "TEAM", "DASH", "SENSE", "PRISM" };
        static readonly string[] UpgradeDescriptions =
        {
            "Move faster around the court.",
            "Return shots from farther away.",
            "Your partner runs and reaches farther.",
            "Dash faster and recover sooner.",
            "See the landing reticle turn urgent earlier.",
            "Player shots fly faster with shifting pearl trails."
        };

        readonly List<Object> ownedObjects = new List<Object>();
        readonly List<AudioClip> ownedAudioClips = new List<AudioClip>();
        readonly int[] upgradeLevels = new int[6];
        readonly SoloUpgrade[] upgradeOffers = new SoloUpgrade[3];
        readonly AudioClip[] shotAudioClips = new AudioClip[4];
        readonly AudioClip[] musicArrangements = new AudioClip[3];
        MaterialPropertyBlock landingMarkerProperties;
        MaterialPropertyBlock playerMarkerProperties;
        Transform player;
        Transform partner;
        Transform rival;
        Transform rivalPartner;
        Transform assignedOpponentReceiver;
        Transform assignedFriendlyReceiver;
        Transform shuttle;
        Transform landingMarker;
        Transform playerMarker;
        Transform partnerReceiverMarker;
        Transform rivalReceiverMarker;
        Transform rivalPartnerReceiverMarker;
        AeroPlayerAnimation playerAnimation;
        AeroPlayerAnimation partnerAnimation;
        AeroPlayerAnimation rivalAnimation;
        AeroPlayerAnimation rivalPartnerAnimation;
        TrailRenderer shuttleTrail;
        TrailRenderer dashTrail;
        AudioSource rallyAudio;
        AudioSource musicAudio;
        AudioSource musicTransitionAudio;
        int activeMusicArrangement;
        int nextMusicArrangement;
        float musicTransitionElapsed;
        bool musicTransitionStarted;
        AudioClip dashAudioClip;
        AudioClip playerPointAudioClip;
        AudioClip rivalPointAudioClip;
        Gamepad rumblingGamepad;
        Transform courtCamera;
        Renderer landingMarkerRenderer;
        Renderer playerMarkerRenderer;
        Mesh landingMarkerMesh;
        Material shuttleMaterial;
        Material corkMaterial;
        Material bandMaterial;
        Material trailMaterial;
        GUIStyle scoreStyle;
        GUIStyle messageStyle;
        GUIStyle scoreTeamStyle;
        GUIStyle labelStyle;
        GUIStyle upgradeButtonStyle;
        GUIStyle upgradeDescriptionStyle;
        GUIStyle upgradeChipStyle;
        GUIStyle hintStyle;
        GUIStyle titleStyle;
        GUIStyle titleEyebrowStyle;
        GUIStyle titleSubtitleStyle;
        GUIStyle titleBodyStyle;
        GUIStyle titleButtonStyle;

        Vector3 flightStart;
        Vector3 flightTarget;
        Vector3 flightVelocity;
        Vector3 previousShuttlePosition;
        Vector3 dashDirection;
        Vector3 playerVelocity;
        Vector3 lastMovementDirection = Vector3.forward;
        Vector3 cameraBasePosition;
        Vector3 cameraRestPosition;
        Vector3 cameraFollowVelocity;
        Vector3 cameraLookRestPosition;
        Vector3 cameraLookFollowVelocity;
        Vector3 courtCameraFollowOffset;
        float flightDuration;
        float flightElapsed;
        float flightExtraArcHeight;
        float shuttleSpinDegreesPerSecond;
        float shuttleSpinAngle;
        float dashTime;
        float dashRecoveryTime;
        float dashCooldown;
        float jumpHeight;
        float jumpVelocity;
        float cameraShakeRemaining;
        float cameraShakeStrength;
        float scorePulseStart = -10f;
        Color scorePulseColor = Color.white;
        float serveDelay;
        float messageDelay;
        float shotInputBufferRemaining;
        float controllerRumbleRemaining;
        float controllerRumbleLow;
        float controllerRumbleHigh;
        float friendlyHomeSide = -1f;
        int playerScore;
        int rivalScore;
        public int PlayerScore => playerScore;
        public int RivalScore => rivalScore;
        int rallyHits;
        int longestRallyHits;
        int smashesHit;
        int playerReturns;
        int partnerReturns;
        int dashUses;
        int nextUpgradeScore = UpgradeScoreInterval;
        int upgradeOfferCount;
        int selectedUpgrade;
        int upgradeInputFrame = -1;
        int upgradeOpenedFrame = -1;
        int runEndOpenedFrame = -1;
        int matchEndInputFrame = -1;
        ShotStyle flightShotStyle;
        ShotStyle bufferedShotStyle;
        bool playerMustReturn;
        bool playerServeReady;
        bool playerServesNext = true;
        bool flightWasPlayerShot;
        bool flightActive;
        bool shotInputBuffered;
        bool servePending;
        bool isDashing;
        bool isPaused;
        bool titleScreenActive = true;
        bool upgradeDraftActive;
        bool matchComplete;
        bool matchWon;
        float musicVolume = DefaultMusicVolume;
        float sfxVolume = DefaultSfxVolume;
        float lastMusicVolume = DefaultMusicVolume;
        float lastSfxVolume = DefaultSfxVolume;
        bool courtLevelView;
        bool showControls;
        MatchMode matchMode = MatchMode.Singles;
        MatchDifficulty matchDifficulty = MatchDifficulty.Club;
        int pointsToWin = 21;
        TitleMenuPage titleMenuPage;
        int titleMenuSelection;
        int pauseMenuSelection;
        int matchEndSelection;
        MenuDirection heldMenuDirection;
        float nextMenuRepeatTime;
        string message = "Move under the shuttle and choose your shot.";

        bool IsSingles => matchMode == MatchMode.Singles;
        float ActiveHalfWidth => IsSingles ? SinglesHalfWidth : CourtHalfWidth;
        float ActiveShotInputBufferDuration => matchDifficulty == MatchDifficulty.Relaxed
            ? RelaxedShotInputBufferDuration : ShotInputBufferDuration;
        float MatchShotPaceMultiplier => matchDifficulty == MatchDifficulty.Relaxed ? 1.1f
            : matchDifficulty == MatchDifficulty.Elite ? .9f : 1f;
        float RivalReactionDelay => matchDifficulty == MatchDifficulty.Relaxed ? .5f
            : matchDifficulty == MatchDifficulty.Elite ? .3f : .4f;
        float RivalMoveSpeed => matchDifficulty == MatchDifficulty.Relaxed ? 3.8f
            : matchDifficulty == MatchDifficulty.Elite ? 4.7f : 4.25f;
        float RivalReturnReach => matchDifficulty == MatchDifficulty.Relaxed ? .92f
            : matchDifficulty == MatchDifficulty.Elite ? 1.12f : 1.02f;
        float PlayerShotReach => 1.7f + upgradeLevels[(int)SoloUpgrade.ExtendedSweetSpot] * .16f
            + jumpHeight * .5f + (matchDifficulty == MatchDifficulty.Relaxed ? RelaxedHitReachBonus : 0f);

        void Awake()
        {
            landingMarkerProperties = new MaterialPropertyBlock();
            playerMarkerProperties = new MaterialPropertyBlock();
        }

        void OnDisable()
        {
            StopControllerRumble();
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) StopControllerRumble();
        }

        void Start()
        {
            Time.timeScale = 1f;
            bool hasMusicPreference = PlayerPrefs.HasKey(MusicVolumePreference);
            bool hasSfxPreference = PlayerPrefs.HasKey(SfxVolumePreference);
            musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumePreference, DefaultMusicVolume));
            sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumePreference, DefaultSfxVolume));
            // Honor existing players' previous master mute on their first launch after this update.
            if (!hasMusicPreference && !hasSfxPreference && PlayerPrefs.GetInt("Frutiger.AudioMuted", 0) != 0)
            {
                musicVolume = 0f;
                sfxVolume = 0f;
                PlayerPrefs.SetFloat(MusicVolumePreference, musicVolume);
                PlayerPrefs.SetFloat(SfxVolumePreference, sfxVolume);
                PlayerPrefs.Save();
            }
            if (musicVolume > .001f) lastMusicVolume = musicVolume;
            if (sfxVolume > .001f) lastSfxVolume = sfxVolume;
            courtLevelView = PlayerPrefs.GetInt("Frutiger.CourtLevelView", 1) != 0;
            showControls = PlayerPrefs.GetInt("Frutiger.ShowControls", 1) != 0;
            matchMode = (MatchMode)Mathf.Clamp(PlayerPrefs.GetInt("Frutiger.MatchMode", (int)MatchMode.Singles), 0, 1);
            matchDifficulty = (MatchDifficulty)Mathf.Clamp(PlayerPrefs.GetInt("Frutiger.MatchDifficulty", (int)MatchDifficulty.Relaxed), 0, 2);
            int savedMatchPoints = PlayerPrefs.GetInt("Frutiger.MatchPoints", 21);
            pointsToWin = savedMatchPoints == 11 || savedMatchPoints == 15 ? savedMatchPoints : 21;
            if (PlayerPrefs.HasKey("Frutiger.Fullscreen"))
                Screen.fullScreen = PlayerPrefs.GetInt("Frutiger.Fullscreen") != 0;
            var playerObject = GameObject.Find("Player silhouette");
            var partnerObject = GameObject.Find("Partner silhouette");
            var rivalObject = GameObject.Find("Rival silhouette");
            var rivalPartnerObject = GameObject.Find("Rival Partner silhouette");
            if (!playerObject || !partnerObject || !rivalObject || !rivalPartnerObject)
            {
                Debug.LogError("The Aero Court scene needs four generated players before the rally can start.");
                enabled = false;
                return;
            }

            player = playerObject.transform;
            partner = partnerObject.transform;
            rival = rivalObject.transform;
            rivalPartner = rivalPartnerObject.transform;
            playerAnimation = playerObject.GetComponent<AeroPlayerAnimation>();
            partnerAnimation = partnerObject.GetComponent<AeroPlayerAnimation>();
            rivalAnimation = rivalObject.GetComponent<AeroPlayerAnimation>();
            rivalPartnerAnimation = rivalPartnerObject.GetComponent<AeroPlayerAnimation>();
            ApplyRosterVisibility();
            Camera mainCamera = Camera.main;
            if (mainCamera)
            {
                courtCamera = mainCamera.transform;
                ApplyCameraView();
            }
            CreateAudioFeedback();
            player.position = new Vector3(0f, GroundY, -4.6f);
            partner.position = new Vector3(-1.3f, GroundY, -2.25f);
            rival.position = new Vector3(0f, GroundY, 4.6f);
            rivalPartner.position = new Vector3(0f, GroundY, 3.25f);
            CreateShuttlecock();
            CreateLandingMarker();
            CreatePlayerMarker();
            CreateReceiverMarkers();
            CreateDashTrail();
            shuttle.position = new Vector3(0f, GroundY + 3.5f, 0f);
            shuttle.rotation = Quaternion.Euler(0f, 0f, 25f);
        }

        void Update()
        {
            UpdateMusicTransition(Mathf.Min(Time.unscaledDeltaTime, .05f));
            Gamepad gamepad = Gamepad.current;
            if (!titleScreenActive && !isPaused && !upgradeDraftActive && !matchComplete
                && (Input.GetKeyDown(KeyCode.F1) || (gamepad != null && gamepad.selectButton.wasPressedThisFrame)))
            {
                showControls = !showControls;
                PlayerPrefs.SetInt("Frutiger.ShowControls", showControls ? 1 : 0);
                PlayerPrefs.Save();
            }
            bool pausePressed = Input.GetKeyDown(KeyCode.Escape)
                || (gamepad != null && gamepad.startButton.wasPressedThisFrame);
            if (pausePressed && !titleScreenActive && !upgradeDraftActive && !matchComplete) SetPaused(!isPaused);

            float deltaTime = Mathf.Min(Time.deltaTime, .05f);
            UpdateControllerRumble(Mathf.Min(Time.unscaledDeltaTime, .05f));
            UpdateCameraFeedback(isPaused ? Mathf.Min(Time.unscaledDeltaTime, .05f) : deltaTime);
            if (titleScreenActive)
            {
                UpdateTitleScreen();
                HandleTitleMenuInput();
                return;
            }
            if (isPaused)
            {
                // Do not route the key/button that opened the pause menu through its controls too.
                if (!pausePressed) HandlePauseMenuInput();
                return;
            }
            if (upgradeDraftActive || matchComplete) return;

            if (servePending)
            {
                serveDelay -= deltaTime;
                if (serveDelay <= 0f) BeginServe();
            }
            if (messageDelay > 0f) messageDelay -= deltaTime;
            if (dashCooldown > 0f) dashCooldown -= deltaTime;

            MovePlayer(deltaTime);
            if (playerServeReady)
            {
                shuttle.position = PlayerServePosition();
                shuttle.up = Vector3.up;
            }
            UpdateFriendlyReceiver();
            MovePartner(deltaTime);
            MoveRival(deltaTime);
            MoveRivalPartner(deltaTime);

            // Read a return against the contact position shown on the previous
            // frame before advancing the shuttle. At low frame rates, advancing
            // first can carry a reachable shuttle through its landing step before
            // the same-frame shot press is checked.
            bool shotLaunchedThisFrame = false;
            bool shotPressed = IsShotInput() && (!IsMouseShotInput() || !MouseIsOverHud());
            if (playerServeReady && shotPressed)
            {
                TryPlayerServe();
                shotLaunchedThisFrame = true;
            }
            else if (flightActive && playerMustReturn)
            {
                if (shotPressed)
                {
                    bufferedShotStyle = CurrentShotStyle();
                    shotInputBuffered = true;
                    shotInputBufferRemaining = ActiveShotInputBufferDuration;
                }
                if (shotInputBuffered)
                {
                    if (TryPlayerShot(bufferedShotStyle))
                    {
                        shotInputBuffered = false;
                        shotLaunchedThisFrame = true;
                    }
                    else
                    {
                        shotInputBufferRemaining -= deltaTime;
                        if (shotInputBufferRemaining <= 0f)
                        {
                            shotInputBuffered = false;
                            ShowMessage(BufferedReturnTimeoutMessage(), 1.1f);
                        }
                    }
                }
            }
            else shotInputBuffered = false;

            if (flightActive && !shotLaunchedThisFrame)
            {
                UpdateShuttlecock(deltaTime);
                if (flightActive && playerMustReturn) TryPartnerReturn();
            }
            UpdatePlayerMarker();
            UpdateAIReceiverMarkers();
            UpdateLandingMarker();
        }

        void UpdateTitleScreen()
        {
            if (!shuttle) return;
            float time = Time.unscaledTime;
            shuttle.position = new Vector3(0f, GroundY + 3.5f + Mathf.Sin(time * 1.35f) * .12f, 0f);
            shuttle.rotation = Quaternion.Euler(0f, time * 42f, 25f + Mathf.Sin(time * .8f) * 5f);
        }

        void StartRally()
        {
            if (!titleScreenActive) return;
            titleScreenActive = false;
            ResetMatchState();
            BeginServe();
        }

        bool ReadMenuNavigation(Gamepad gamepad, out bool up, out bool down, out bool left, out bool right)
        {
            up = Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
            down = Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
            left = Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A);
            right = Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
            bool keyboardPressed = up || down || left || right;

            MenuDirection controllerDirection = MenuDirection.None;
            if (gamepad != null)
            {
                Vector2 dpad = gamepad.dpad.ReadValue();
                Vector2 stick = gamepad.leftStick.ReadValue();
                Vector2 axis = dpad.sqrMagnitude >= .5f ? dpad : stick;
                if (axis.sqrMagnitude >= MenuStickDeadzone * MenuStickDeadzone)
                {
                    if (Mathf.Abs(axis.x) > Mathf.Abs(axis.y) + .14f)
                        controllerDirection = axis.x < 0f ? MenuDirection.Left : MenuDirection.Right;
                    else
                        controllerDirection = axis.y < 0f ? MenuDirection.Down : MenuDirection.Up;
                }
            }

            if (keyboardPressed)
            {
                heldMenuDirection = controllerDirection;
                nextMenuRepeatTime = Time.unscaledTime + MenuRepeatDelay;
                return true;
            }

            if (controllerDirection == MenuDirection.None)
            {
                heldMenuDirection = MenuDirection.None;
                nextMenuRepeatTime = 0f;
                return false;
            }

            bool navigate = controllerDirection != heldMenuDirection || Time.unscaledTime >= nextMenuRepeatTime;
            if (controllerDirection != heldMenuDirection)
            {
                heldMenuDirection = controllerDirection;
                nextMenuRepeatTime = Time.unscaledTime + MenuRepeatDelay;
            }
            else if (navigate)
            {
                nextMenuRepeatTime = Time.unscaledTime + MenuRepeatInterval;
            }

            if (navigate)
            {
                up = controllerDirection == MenuDirection.Up;
                down = controllerDirection == MenuDirection.Down;
                left = controllerDirection == MenuDirection.Left;
                right = controllerDirection == MenuDirection.Right;
            }
            return navigate;
        }

        void HandleTitleMenuInput()
        {
            Gamepad gamepad = Gamepad.current;
            ReadMenuNavigation(gamepad, out bool up, out bool down, out bool left, out bool right);
            bool confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
                || (gamepad != null && (gamepad.buttonSouth.wasPressedThisFrame || gamepad.startButton.wasPressedThisFrame));
            bool back = Input.GetKeyDown(KeyCode.Escape)
                || (gamepad != null && gamepad.buttonEast.wasPressedThisFrame);

            if (titleMenuPage != TitleMenuPage.Home)
            {
                int optionCount = titleMenuPage == TitleMenuPage.Settings ? 5
                    : titleMenuPage == TitleMenuPage.MatchSetup ? 5 : 1;
                if (up) titleMenuSelection = (titleMenuSelection + optionCount - 1) % optionCount;
                if (down) titleMenuSelection = (titleMenuSelection + 1) % optionCount;
                if (titleMenuPage == TitleMenuPage.Settings && titleMenuSelection < 4 && (left || right))
                    AdjustSetting(titleMenuSelection, right ? 1f : -1f);
                if (titleMenuPage == TitleMenuPage.MatchSetup && titleMenuSelection < 3 && (left || right))
                    AdjustMatchOption(titleMenuSelection, right ? 1 : -1);
                if (back)
                {
                    titleMenuPage = TitleMenuPage.Home;
                    titleMenuSelection = 0;
                }
                else if (confirm) ActivateTitleMenuOption(titleMenuSelection);
                return;
            }

            if (up) titleMenuSelection = (titleMenuSelection + 4) % 5;
            else if (down) titleMenuSelection = (titleMenuSelection + 1) % 5;
            if (titleMenuSelection == 0 && (left || right))
                titleMenuSelection = left ? 1 : 2;
            else if (right && (titleMenuSelection == 1 || titleMenuSelection == 3)) titleMenuSelection++;
            else if (left && (titleMenuSelection == 2 || titleMenuSelection == 4)) titleMenuSelection--;
            if (confirm) ActivateTitleMenuOption(titleMenuSelection);
        }

        void ActivateTitleMenuOption(int option)
        {
            if (titleMenuPage == TitleMenuPage.Home)
            {
                switch (option)
                {
                    case 0: StartRally(); break;
                    case 1: titleMenuPage = TitleMenuPage.MatchSetup; titleMenuSelection = 0; break;
                    case 2: titleMenuPage = TitleMenuPage.Controls; titleMenuSelection = 0; break;
                    case 3: titleMenuPage = TitleMenuPage.Settings; titleMenuSelection = 0; break;
                    default: Application.Quit(); break;
                }
                return;
            }

            if (titleMenuPage == TitleMenuPage.MatchSetup)
            {
                if (option < 3) ToggleMatchOption(option);
                else if (option == 3) StartRally();
                else
                {
                    titleMenuPage = TitleMenuPage.Home;
                    titleMenuSelection = 0;
                }
                return;
            }

            if (titleMenuPage == TitleMenuPage.Settings && option < 4)
            {
                ToggleSetting(option);
                return;
            }

            titleMenuPage = TitleMenuPage.Home;
            titleMenuSelection = 0;
        }

        void ToggleSetting(int option)
        {
            if (option == 0)
            {
                SetMusicVolume(musicVolume > .001f ? 0f : Mathf.Max(.1f, lastMusicVolume));
            }
            else if (option == 1)
            {
                SetSfxVolume(sfxVolume > .001f ? 0f : Mathf.Max(.1f, lastSfxVolume));
            }
            else if (option == 2)
            {
                bool requestedFullscreen = !Screen.fullScreen;
                Screen.fullScreen = requestedFullscreen;
                PlayerPrefs.SetInt("Frutiger.Fullscreen", requestedFullscreen ? 1 : 0);
                PlayerPrefs.Save();
            }
            else if (option == 3)
            {
                courtLevelView = !courtLevelView;
                ApplyCameraView();
                PlayerPrefs.SetInt("Frutiger.CourtLevelView", courtLevelView ? 1 : 0);
                PlayerPrefs.Save();
            }
            else
            {
                titleMenuPage = TitleMenuPage.Home;
                titleMenuSelection = 0;
            }
        }

        void AdjustSetting(int option, float direction)
        {
            if (option == 0) SetMusicVolume(musicVolume + direction * .05f);
            else if (option == 1) SetSfxVolume(sfxVolume + direction * .05f);
            else ToggleSetting(option);
        }

        void ToggleMatchOption(int option)
        {
            if (option == 0)
            {
                matchMode = IsSingles ? MatchMode.Doubles : MatchMode.Singles;
                ApplyRosterVisibility();
                PlayerPrefs.SetInt("Frutiger.MatchMode", (int)matchMode);
                PlayerPrefs.Save();
                return;
            }
            AdjustMatchOption(option, 1);
        }

        void AdjustMatchOption(int option, int direction)
        {
            int step = direction < 0 ? -1 : 1;
            if (option == 0)
            {
                matchMode = step < 0 ? MatchMode.Singles : MatchMode.Doubles;
                ApplyRosterVisibility();
                PlayerPrefs.SetInt("Frutiger.MatchMode", (int)matchMode);
            }
            else if (option == 1)
            {
                matchDifficulty = (MatchDifficulty)(((int)matchDifficulty + step + 3) % 3);
                PlayerPrefs.SetInt("Frutiger.MatchDifficulty", (int)matchDifficulty);
            }
            else if (option == 2)
            {
                int targetIndex = pointsToWin == 11 ? 0 : pointsToWin == 15 ? 1 : 2;
                targetIndex = (targetIndex + step + MatchPointTargets.Length) % MatchPointTargets.Length;
                pointsToWin = MatchPointTargets[targetIndex];
                PlayerPrefs.SetInt("Frutiger.MatchPoints", pointsToWin);
            }
            PlayerPrefs.Save();
        }

        void ApplyRosterVisibility()
        {
            bool showTeamSupport = !IsSingles;
            if (partner) partner.gameObject.SetActive(showTeamSupport);
            if (rivalPartner) rivalPartner.gameObject.SetActive(showTeamSupport);
        }

        void ApplyCameraView()
        {
            if (!courtCamera) return;
            cameraBasePosition = courtLevelView ? new Vector3(0f, 3.85f, -13f) : new Vector3(12f, 10f, -19f);
            courtCameraFollowOffset = new Vector3(-1.3f, 1.55f, -3.7f);
            cameraRestPosition = CameraTargetPosition();
            cameraLookRestPosition = CameraLookTarget();
            courtCamera.position = cameraRestPosition;
            courtCamera.LookAt(cameraLookRestPosition);
            Camera camera = courtCamera.GetComponent<Camera>();
            if (camera) camera.fieldOfView = courtLevelView ? 55f : 44f;
            cameraFollowVelocity = Vector3.zero;
            cameraLookFollowVelocity = Vector3.zero;
            lastMovementDirection = CameraForwardOnCourt();
        }

        Vector3 CameraTargetPosition()
        {
            if (!player || titleScreenActive) return cameraBasePosition;
            if (courtLevelView) return player.position + courtCameraFollowOffset;

            Vector3 travel = player.position - new Vector3(0f, GroundY, -4.6f);
            return cameraBasePosition + new Vector3(
                Mathf.Clamp(travel.x * .55f, -1.5f, 1.5f) * .45f,
                Mathf.Clamp(travel.y * .08f, 0f, .12f) * .45f,
                Mathf.Clamp(travel.z * .15f, -.3f, .4f) * .45f);
        }

        Vector3 CameraLookTarget()
        {
            if (!courtLevelView || titleScreenActive || !player)
                return courtLevelView ? new Vector3(0f, .7f, 0f) : new Vector3(0f, .3f, 0f);

            Vector3 focus = player.position + new Vector3(-1.3f, 2.15f, 8.5f);
            if (flightActive && shuttle) focus = Vector3.Lerp(focus, shuttle.position, .18f);
            return focus;
        }

        void CreateAudioFeedback()
        {
            Camera mainCamera = Camera.main;
            if (mainCamera && !mainCamera.GetComponent<AudioListener>())
                mainCamera.gameObject.AddComponent<AudioListener>();

            rallyAudio = gameObject.AddComponent<AudioSource>();
            rallyAudio.playOnAwake = false;
            rallyAudio.spatialBlend = 0f;
            rallyAudio.volume = .48f * sfxVolume;
            rallyAudio.dopplerLevel = 0f;

            musicAudio = gameObject.AddComponent<AudioSource>();
            musicAudio.playOnAwake = false;
            musicAudio.loop = false;
            musicAudio.spatialBlend = 0f;
            musicAudio.volume = musicVolume;
            musicAudio.dopplerLevel = 0f;
            musicTransitionAudio = gameObject.AddComponent<AudioSource>();
            musicTransitionAudio.playOnAwake = false;
            musicTransitionAudio.loop = false;
            musicTransitionAudio.spatialBlend = 0f;
            musicTransitionAudio.volume = 0f;
            musicTransitionAudio.dopplerLevel = 0f;
            musicArrangements[0] = CreateAeroMusicArrangement(0);
            musicArrangements[1] = CreateAeroMusicArrangement(1);
            musicArrangements[2] = CreateAeroMusicArrangement(2);
            musicAudio.clip = musicArrangements[0];
            musicAudio.Play();

            shotAudioClips[(int)ShotStyle.Clear] = CreateTone("Aero clear chime", 720f, 510f, .22f, .16f);
            shotAudioClips[(int)ShotStyle.Drop] = CreateTone("Feather drop ping", 920f, 660f, .18f, .14f);
            shotAudioClips[(int)ShotStyle.Drive] = CreateTone("Glass drive snap", 460f, 190f, .14f, .2f);
            shotAudioClips[(int)ShotStyle.Smash] = CreateTone("Sky smash thump", 250f, 78f, .3f, .24f);
            dashAudioClip = CreateTone("Aero dash sweep", 180f, 680f, .19f, .18f);
            playerPointAudioClip = CreateTone("Aqua point arpeggio", 520f, 920f, .42f, .2f);
            rivalPointAudioClip = CreateTone("Coral point fall", 660f, 250f, .38f, .17f);
        }

        void SetMusicVolume(float volume)
        {
            musicVolume = Mathf.Clamp01(volume);
            if (musicVolume > .001f) lastMusicVolume = musicVolume;
            ApplyMusicMix();
            PlayerPrefs.SetFloat(MusicVolumePreference, musicVolume);
            PlayerPrefs.Save();
        }

        void UpdateMusicTransition(float deltaTime)
        {
            if (!musicAudio || musicArrangements.Length == 0) return;
            if (!musicTransitionStarted)
            {
                if (!musicAudio.clip || musicAudio.time < musicAudio.clip.length - MusicCrossfadeDuration) return;
                nextMusicArrangement = (activeMusicArrangement + 1) % musicArrangements.Length;
                musicTransitionAudio.clip = musicArrangements[nextMusicArrangement];
                musicTransitionAudio.time = 0f;
                musicTransitionAudio.Play();
                musicTransitionStarted = true;
                musicTransitionElapsed = 0f;
            }

            musicTransitionElapsed = Mathf.Min(MusicCrossfadeDuration, musicTransitionElapsed + deltaTime);
            ApplyMusicMix();
            if (musicTransitionElapsed < MusicCrossfadeDuration) return;

            musicAudio.Stop();
            AudioSource finishedSource = musicAudio;
            musicAudio = musicTransitionAudio;
            musicTransitionAudio = finishedSource;
            activeMusicArrangement = nextMusicArrangement;
            musicTransitionStarted = false;
            musicTransitionElapsed = 0f;
            musicTransitionAudio.volume = 0f;
            ApplyMusicMix();
        }

        void ApplyMusicMix()
        {
            if (!musicAudio) return;
            if (!musicTransitionStarted)
            {
                musicAudio.volume = musicVolume;
                if (musicTransitionAudio) musicTransitionAudio.volume = 0f;
                return;
            }

            float blend = Mathf.Clamp01(musicTransitionElapsed / MusicCrossfadeDuration);
            musicAudio.volume = musicVolume * Mathf.Cos(blend * Mathf.PI * .5f);
            if (musicTransitionAudio)
                musicTransitionAudio.volume = musicVolume * Mathf.Sin(blend * Mathf.PI * .5f);
        }

        void SetSfxVolume(float volume)
        {
            sfxVolume = Mathf.Clamp01(volume);
            if (sfxVolume > .001f) lastSfxVolume = sfxVolume;
            if (rallyAudio) rallyAudio.volume = .48f * sfxVolume;
            PlayerPrefs.SetFloat(SfxVolumePreference, sfxVolume);
            PlayerPrefs.Save();
        }

        AudioClip CreateAeroMusicArrangement(int arrangementIndex)
        {
            const int sampleRate = 22050;
            const int beatsPerArrangement = 64;
            int[][] rootsByArrangement =
            {
                new[] { 50, 57, 53, 45, 48, 55, 50, 57 }, // Dm, Bb, F, C with a bright lift.
                new[] { 53, 60, 55, 48, 50, 57, 53, 48 }, // F, C, G, C: glassy and buoyant.
                new[] { 55, 62, 59, 48, 57, 50, 55, 48 }  // G, D, Bm, C: warm sunlit bounce.
            };
            int[][] voicingsByArrangement =
            {
                new[] { 0, 3, 7, 10 }, new[] { 0, 4, 7, 11 }, new[] { 0, 4, 7, 9 }, new[] { 0, 3, 7, 9 },
                new[] { 0, 4, 7, 9 }, new[] { 0, 4, 7, 11 }, new[] { 0, 4, 7, 10 }, new[] { 0, 4, 7, 9 },
                new[] { 0, 4, 7, 9 }, new[] { 0, 4, 7, 11 }, new[] { 0, 4, 7, 10 }, new[] { 0, 4, 7, 9 },
                new[] { 0, 3, 7, 10 }, new[] { 0, 4, 7, 11 }, new[] { 0, 4, 7, 9 }, new[] { 0, 4, 7, 11 },
                new[] { 0, 4, 7, 11 }, new[] { 0, 4, 7, 9 }, new[] { 0, 3, 7, 10 }, new[] { 0, 4, 7, 11 },
                new[] { 0, 4, 7, 9 }, new[] { 0, 4, 7, 11 }, new[] { 0, 3, 7, 10 }, new[] { 0, 4, 7, 11 }
            };
            int[][] melodies =
            {
                new[] { 74, -1, 77, 81, -1, 79, 77, -1, 74, 77, 81, -1, 84, 81, 79, -1,
                    76, -1, 79, 84, 86, -1, 84, 81, 79, 76, -1, 74, 77, -1, 74, -1 },
                new[] { 77, 81, -1, 84, 86, -1, 84, 81, 79, -1, 84, 88, -1, 86, 84, -1,
                    81, 84, 88, -1, 89, 88, -1, 84, 86, -1, 84, 81, 79, 81, -1, -1 },
                new[] { 79, -1, 83, 86, 88, 86, -1, 83, 81, -1, 86, 91, 88, -1, 86, -1,
                    83, 86, -1, 88, 91, 88, 86, -1, 83, -1, 81, 79, 81, 83, -1, -1 }
            };
            const int bpm = 112;
            float beatDuration = 60f / bpm;
            float arrangementDuration = beatsPerArrangement * beatDuration;
            int frameCount = Mathf.RoundToInt(sampleRate * arrangementDuration);
            var samples = new float[frameCount * 2];
            int[] chordRoots = rootsByArrangement[arrangementIndex];
            int[] melodyNotes = melodies[arrangementIndex];
            var frequencyByMidi = new float[128];
            for (int note = 0; note < frequencyByMidi.Length; note++) frequencyByMidi[note] = MidiFrequency(note);
            var padFrequencies = new float[chordRoots.Length, 4];
            for (int bar = 0; bar < chordRoots.Length; bar++)
                for (int voice = 0; voice < 4; voice++)
                    padFrequencies[bar, voice] = frequencyByMidi[chordRoots[bar] + voicingsByArrangement[arrangementIndex * 8 + bar][voice] + 12];
            float melodyBrightness = arrangementIndex == 1 ? .17f : arrangementIndex == 2 ? .145f : .155f;
            float padBrightness = arrangementIndex == 2 ? .026f : .031f;
            float arpeggioLevel = arrangementIndex == 0 ? .047f : arrangementIndex == 1 ? .064f : .055f;

            for (int frame = 0; frame < frameCount; frame++)
            {
                float time = frame / (float)sampleRate;
                float beatPosition = time / beatDuration;
                int beat = Mathf.FloorToInt(beatPosition) % beatsPerArrangement;
                int bar = (beat / 4) % chordRoots.Length;
                int phrase = beat / 32;
                float beatFraction = beatPosition - Mathf.Floor(beatPosition);
                float barTime = beatPosition % 4f * beatDuration;
                int eighthAbsolute = Mathf.FloorToInt(beatPosition * 2f);
                int eighth = eighthAbsolute % melodyNotes.Length;
                float eighthDuration = beatDuration * .5f;
                float eighthTime = (beatPosition * 2f - Mathf.Floor(beatPosition * 2f)) * eighthDuration;
                float padEnvelope = Mathf.Min(Mathf.Clamp01(barTime / .11f), Mathf.Clamp01((4f * beatDuration - barTime) / .16f));
                float pad = 0f;
                for (int voice = 0; voice < 4; voice++)
                {
                    float frequency = padFrequencies[bar, voice];
                    float phase = 2f * Mathf.PI * frequency * barTime;
                    float shimmer = arrangementIndex == 1 ? .2f * Mathf.Sin(phase * 2.01f) : .16f * Mathf.Sin(phase * 2f);
                    pad += (Mathf.Sin(phase) + shimmer) * padBrightness * padEnvelope;
                }

                int melodyNote = melodyNotes[eighth];
                if (melodyNote >= 0 && phrase == 1 && eighth % 8 == 4) melodyNote += 12;
                float melody = 0f;
                if (melodyNote >= 0)
                {
                    float frequency = frequencyByMidi[melodyNote];
                    float attack = Mathf.Clamp01(eighthTime / .008f);
                    float decay = Mathf.Exp(-eighthTime * (arrangementIndex == 0 ? 5.5f : arrangementIndex == 1 ? 7.2f : 6.2f));
                    float phase = 2f * Mathf.PI * frequency * eighthTime;
                    float overtone = arrangementIndex == 1 ? .27f * Mathf.Sin(phase * 2f) + .09f * Mathf.Sin(phase * 3f)
                        : .2f * Mathf.Sin(phase * 2f) + .05f * Mathf.Sin(phase * 3f);
                    melody = (Mathf.Sin(phase) + overtone) * attack * decay * melodyBrightness;
                }

                float bass = 0f;
                if (beat % 4 == 0 || beat % 4 == 2)
                {
                    int bassNote = chordRoots[bar] - 12 + (beat % 4 == 2 ? 7 : 0);
                    float bassTime = beatFraction * beatDuration;
                    float bassEnvelope = Mathf.Clamp01(bassTime / .008f) * Mathf.Exp(-bassTime * 5.2f);
                    float bassPhase = 2f * Mathf.PI * frequencyByMidi[bassNote] * bassTime;
                    bass = (Mathf.Sin(bassPhase) + .14f * Mathf.Sin(bassPhase * 2f)) * bassEnvelope * .11f;
                }

                float arpeggio = 0f;
                if (eighthAbsolute % 4 == (arrangementIndex == 2 ? 3 : 1))
                {
                    float arpeggioTime = eighthTime;
                    int intervalIndex = (eighthAbsolute + arrangementIndex * 2) % 4;
                    int arpNote = chordRoots[bar] + voicingsByArrangement[arrangementIndex * 8 + bar][intervalIndex] + (arrangementIndex == 2 ? 24 : 19);
                    float arpPhase = 2f * Mathf.PI * frequencyByMidi[arpNote] * arpeggioTime;
                    float arpEnvelope = Mathf.Clamp01(arpeggioTime / .006f) * Mathf.Exp(-arpeggioTime * (arrangementIndex == 1 ? 11f : 8f));
                    float body = Mathf.Sin(arpPhase) + .32f * Mathf.Sin(arpPhase * 2f);
                    if (arrangementIndex == 2) body += .12f * Mathf.Sin(arpPhase * 3f);
                    arpeggio = body * arpEnvelope * arpeggioLevel;
                }

                float kick = 0f;
                if (beat % 4 == 0)
                {
                    float pitchSweep = 88f * beatFraction - 20f * beatFraction * beatFraction;
                    float kickPhase = 2f * Mathf.PI * pitchSweep * beatDuration;
                    kick = Mathf.Sin(kickPhase) * Mathf.Exp(-beatFraction * 25f) * .082f;
                }

                float percussion = 0f;
                if (beat % 4 == 2)
                    percussion = NoiseSample(frame + arrangementIndex * 177013) * Mathf.Exp(-beatFraction * 35f) * .014f;
                if (eighthAbsolute % 2 == 1)
                    percussion += NoiseSample(frame + arrangementIndex * 311009) * Mathf.Exp(-eighthTime * 56f) * .011f;

                float edge = Mathf.Min(Mathf.Clamp01(time / .025f), Mathf.Clamp01((arrangementDuration - time) / .025f));
                float center = (pad + bass + kick + percussion) * edge;
                float melodyPan = ((eighth % 6) - 2.5f) * .012f;
                float arpeggioPan = (eighth % 2 == 0 ? .035f : -.035f);
                samples[frame * 2] = Mathf.Clamp(center + (melody + arpeggio) * edge + melody * melodyPan + arpeggio * arpeggioPan, -.9f, .9f);
                samples[frame * 2 + 1] = Mathf.Clamp(center + (melody + arpeggio) * edge - melody * melodyPan - arpeggio * arpeggioPan, -.9f, .9f);
            }

            string[] arrangementNames = { "Lagoon Carousel", "Canopy Bells", "Sunlit Rally" };
            AudioClip clip = AudioClip.Create("Frutiger " + arrangementNames[arrangementIndex], frameCount, 2, sampleRate, false);
            clip.SetData(samples, 0);
            ownedAudioClips.Add(clip);
            return clip;
        }

        static float MidiFrequency(int midiNote)
        {
            return 440f * Mathf.Pow(2f, (midiNote - 69) / 12f);
        }

        static float NoiseSample(int frame)
        {
            unchecked
            {
                uint value = (uint)frame + 0x9e3779b9u;
                value ^= value >> 16;
                value *= 0x7feb352du;
                value ^= value >> 15;
                value *= 0x846ca68bu;
                value ^= value >> 16;
                return ((value & 0xffffu) / 32767.5f) - 1f;
            }
        }

        AudioClip CreateTone(string clipName, float startFrequency, float endFrequency, float duration, float volume)
        {
            const int sampleRate = 22050;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            var samples = new float[sampleCount];
            float phase = 0f;
            for (int i = 0; i < sampleCount; i++)
            {
                float normalized = i / (float)(sampleCount - 1);
                float time = i / (float)sampleRate;
                float frequency = Mathf.Lerp(startFrequency, endFrequency, normalized);
                phase += Mathf.PI * 2f * frequency / sampleRate;
                float attack = Mathf.Clamp01(time / .008f);
                float release = Mathf.Pow(1f - normalized, 2.2f);
                float tone = Mathf.Sin(phase) + .2f * Mathf.Sin(phase * 2f);
                samples[i] = tone * attack * release * volume;
            }

            AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            ownedAudioClips.Add(clip);
            return clip;
        }

        void PlayShotAudio(ShotStyle style)
        {
            PlayAudioClip(shotAudioClips[(int)style]);
        }

        void PlayAudioClip(AudioClip clip, float volume = 1f)
        {
            if (rallyAudio && clip) rallyAudio.PlayOneShot(clip, volume);
        }

        void MovePlayer(float deltaTime)
        {
            Gamepad gamepad = Gamepad.current;
            Vector2 directionInput = gamepad != null ? gamepad.leftStick.ReadValue() : Vector2.zero;
            if (gamepad != null && gamepad.dpad.ReadValue().sqrMagnitude > directionInput.sqrMagnitude)
                directionInput = gamepad.dpad.ReadValue();

            Vector2 keyboardInput = new Vector2(
                (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f),
                (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f));
            if (keyboardInput.sqrMagnitude > directionInput.sqrMagnitude) directionInput = keyboardInput;
            directionInput = Vector2.ClampMagnitude(directionInput, 1f);
            if (playerServeReady) directionInput = Vector2.zero;
            Vector3 forward = CameraForwardOnCourt();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 direction = right * directionInput.x + forward * directionInput.y;
            if (direction.sqrMagnitude > .01f) lastMovementDirection = direction.normalized;

            if (!playerServeReady && (Input.GetKeyDown(KeyCode.Space) || (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame)) && jumpHeight <= .01f)
                jumpVelocity = 5.1f;
            bool dashPressed = !playerServeReady && (Input.GetKeyDown(KeyCode.LeftShift) || (gamepad != null && gamepad.rightShoulder.wasPressedThisFrame));
            if (dashPressed && dashCooldown <= 0f)
            {
                dashDirection = direction.sqrMagnitude > .01f ? direction.normalized : lastMovementDirection;
                dashTime = .16f;
                dashRecoveryTime = 0f;
                dashCooldown = Mathf.Max(.55f, 1.05f - upgradeLevels[(int)SoloUpgrade.TurboDash] * .1f);
                isDashing = true;
                dashUses++;
                if (dashTrail)
                {
                    dashTrail.Clear();
                    dashTrail.emitting = true;
                }
                AeroHitEffect.Spawn(player.position + Vector3.up * .82f, new Color(.26f, .96f, 1f), .82f);
                PlayAudioClip(dashAudioClip, .75f);
                TriggerControllerRumble(.18f, .46f, .12f);
            }
            else if (dashPressed) ShowMessage("Aero dash is recharging.", .55f);

            bool dashActive = dashTime > 0f;
            float speed = dashActive ? 12f + upgradeLevels[(int)SoloUpgrade.TurboDash] * .65f : 4.6f;
            speed *= 1f + upgradeLevels[(int)SoloUpgrade.AeroLaces] * .07f;
            if (dashActive)
            {
                direction = dashDirection;
                dashTime -= deltaTime;
                if (dashTime <= 0f)
                {
                    dashRecoveryTime = .14f;
                    if (dashTrail) dashTrail.emitting = false;
                }
                playerVelocity = direction * speed;
            }
            else
            {
                isDashing = false;
                Vector3 desiredVelocity = direction * speed;
                float acceleration = dashRecoveryTime > 0f
                    ? Mathf.Max(70f, speed * 18f) : direction.sqrMagnitude > .001f ? 24f : 31f;
                playerVelocity = Vector3.MoveTowards(playerVelocity, desiredVelocity, acceleration * deltaTime);
                dashRecoveryTime = Mathf.Max(0f, dashRecoveryTime - deltaTime);
            }

            Vector3 next = player.position + playerVelocity * deltaTime;
            jumpHeight += jumpVelocity * deltaTime;
            jumpVelocity -= 13.5f * deltaTime;
            if (jumpHeight <= 0f)
            {
                jumpHeight = 0f;
                jumpVelocity = 0f;
            }

            float clampedX = Mathf.Clamp(next.x, -ActiveHalfWidth + .25f, ActiveHalfWidth - .25f);
            float clampedZ = Mathf.Clamp(next.z, -CourtHalfLength + .45f, -.42f);
            if (!Mathf.Approximately(next.x, clampedX)) playerVelocity.x = 0f;
            if (!Mathf.Approximately(next.z, clampedZ)) playerVelocity.z = 0f;
            next.x = clampedX;
            next.z = clampedZ;
            next.y = GroundY + jumpHeight;
            player.position = next;
        }

        Vector3 CameraForwardOnCourt()
        {
            if (!courtCamera) return Vector3.forward;
            Vector3 forward = courtCamera.forward;
            forward.y = 0f;
            return forward.sqrMagnitude > .001f ? forward.normalized : Vector3.forward;
        }

        void MoveRival(float deltaTime)
        {
            if (!flightActive || playerMustReturn || assignedOpponentReceiver != rival || flightElapsed < RivalReactionDelay) return;
            Vector3 destination = new Vector3(flightTarget.x, GroundY, flightTarget.z + .25f);
            destination.x = Mathf.Clamp(destination.x, -ActiveHalfWidth + .3f, ActiveHalfWidth - .3f);
            destination.z = Mathf.Clamp(destination.z, .42f, CourtHalfLength - .45f);
            rival.position = Vector3.MoveTowards(rival.position, destination, RivalMoveSpeed * deltaTime);
        }

        void MoveRivalPartner(float deltaTime)
        {
            MoveRivalSupport(rivalPartner, 0f, 3.25f, deltaTime);
        }

        void MoveRivalSupport(Transform member, float homeX, float homeZ, float deltaTime)
        {
            if (!member || IsSingles) return;
            Vector3 destination = new Vector3(homeX, GroundY, homeZ);
            if (flightActive && !playerMustReturn && assignedOpponentReceiver == member && flightElapsed >= RivalReactionDelay)
            {
                destination.x = Mathf.Clamp(flightTarget.x, -ActiveHalfWidth + .4f, ActiveHalfWidth - .4f);
                destination.z = Mathf.Clamp(flightTarget.z, .42f, CourtHalfLength - .45f);
            }
            member.position = Vector3.MoveTowards(member.position, destination, RivalMoveSpeed * deltaTime);
        }

        Transform ChooseClosestOpponent()
        {
            if (IsSingles) return rival;
            Transform closest = rival;
            float closestDistance = HorizontalDistance(rival.position, flightTarget);
            float partnerDistance = HorizontalDistance(rivalPartner.position, flightTarget);
            if (partnerDistance < closestDistance)
                closest = rivalPartner;
            return closest;
        }

        AeroPlayerAnimation GetOpponentAnimation(Transform opponent)
        {
            if (opponent == rivalPartner) return rivalPartnerAnimation;
            return rivalAnimation;
        }

        void MovePartner(float deltaTime)
        {
            if (IsSingles) return;
            // Avoid swapping formation every time the player crosses the centre by a few pixels.
            if (player.position.x > .65f) friendlyHomeSide = -1f;
            else if (player.position.x < -.65f) friendlyHomeSide = 1f;
            MoveFriendlySupport(partner, assignedFriendlyReceiver, friendlyHomeSide * 1.3f, -2.25f, deltaTime);
        }

        void UpdateFriendlyReceiver()
        {
            if (IsSingles || !flightActive || !playerMustReturn)
            {
                assignedFriendlyReceiver = null;
                return;
            }

            float timeToLanding = Mathf.Max(0f, flightDuration - flightElapsed);
            float playerDistance = HorizontalDistance(player.position, flightTarget);
            float partnerDistance = HorizontalDistance(partner.position, flightTarget);
            float playerReach = PlayerShotReach;
            // A shot landing at the controlled player belongs to them; partners
            // cover it again if the player moves away from the landing spot.
            if (playerDistance <= playerReach * .75f)
            {
                assignedFriendlyReceiver = null;
                return;
            }
            bool playerCannotReach = playerDistance - playerReach > timeToLanding * 4.6f;
            if (!assignedFriendlyReceiver)
            {
                if (playerCannotReach || partnerDistance + .85f < playerDistance)
                    assignedFriendlyReceiver = partner;
                return;
            }

            if (!playerCannotReach && playerDistance + .45f < partnerDistance)
                assignedFriendlyReceiver = null;
        }

        void CreatePlayerMarker()
        {
            var marker = new GameObject("Player court marker");
            ownedObjects.Add(marker);
            playerMarker = marker.transform;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            AddSegmentedRing(vertices, triangles, .68f, .625f, 48, 0f);
            AddSegmentedRing(vertices, triangles, .81f, .76f, 4, .38f);
            var mesh = new Mesh { name = "Generated player court marker" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            ownedObjects.Add(mesh);
            marker.AddComponent<MeshFilter>().sharedMesh = mesh;
            playerMarkerRenderer = marker.AddComponent<MeshRenderer>();
            playerMarkerRenderer.sharedMaterial = CreateMaterial("Universal Render Pipeline/Lit", new Color(.65f, 1f, .95f), .7f, .7f);
            playerMarkerRenderer.shadowCastingMode = ShadowCastingMode.Off;
            playerMarkerRenderer.receiveShadows = false;
            marker.SetActive(false);
        }

        void UpdatePlayerMarker()
        {
            if (!playerMarker) return;
            if (!playerMarker.gameObject.activeSelf) playerMarker.gameObject.SetActive(true);
            playerMarker.position = new Vector3(player.position.x, GroundY + .14f, player.position.z);
            bool contactWindow = flightActive && playerMustReturn && CanPlayerReachShuttle();
            float pulse = Mathf.Sin(Time.time * (contactWindow ? 10f : 2.4f)) * .5f + .5f;
            float scale = contactWindow ? Mathf.Lerp(.94f, 1.14f, pulse) : 1f + (pulse - .5f) * .07f;
            playerMarker.localScale = Vector3.one * scale;

            Color aqua = new Color(.65f, 1f, .95f);
            Color coral = new Color(1f, .53f, .43f);
            Color tint = contactWindow ? Color.Lerp(aqua, coral, .78f) : aqua;
            float brightness = contactWindow ? Mathf.Lerp(.86f, 1.22f, pulse) : .82f;
            playerMarkerProperties.Clear();
            playerMarkerProperties.SetColor(BaseColorId, tint * brightness);
            playerMarkerProperties.SetColor(ColorId, tint * brightness);
            playerMarkerProperties.SetColor(EmissionColorId, tint * (contactWindow ? Mathf.Lerp(.65f, 1.5f, pulse) : .7f));
            playerMarkerRenderer.SetPropertyBlock(playerMarkerProperties);
        }

        void CreateReceiverMarkers()
        {
            Material friendlyMaterial = CreateMaterial("Universal Render Pipeline/Lit", new Color(.62f, 1f, .48f), .72f, 1.2f);
            Material opponentMaterial = CreateMaterial("Universal Render Pipeline/Lit", new Color(1f, .64f, .76f), .72f, 1.1f);
            partnerReceiverMarker = CreateReceiverMarker("Partner coverage reticle", friendlyMaterial);
            rivalReceiverMarker = CreateReceiverMarker("Rival coverage reticle", opponentMaterial);
            rivalPartnerReceiverMarker = CreateReceiverMarker("Rival partner coverage reticle", opponentMaterial);
        }

        Transform CreateReceiverMarker(string objectName, Material material)
        {
            var marker = new GameObject(objectName);
            marker.transform.SetParent(transform, false);
            marker.AddComponent<MeshFilter>().sharedMesh = landingMarkerMesh;
            var renderer = marker.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            marker.SetActive(false);
            return marker.transform;
        }

        void UpdateAIReceiverMarkers()
        {
            Transform friendlyReceiver = flightActive && playerMustReturn ? assignedFriendlyReceiver : null;
            Transform opponentReceiver = flightActive && !playerMustReturn ? assignedOpponentReceiver : null;
            UpdateReceiverMarker(partnerReceiverMarker, partner, friendlyReceiver);
            UpdateReceiverMarker(rivalReceiverMarker, rival, opponentReceiver);
            UpdateReceiverMarker(rivalPartnerReceiverMarker, rivalPartner, opponentReceiver);
        }

        void UpdateReceiverMarker(Transform marker, Transform target, Transform selected)
        {
            bool show = marker && target == selected;
            if (marker && marker.gameObject.activeSelf != show) marker.gameObject.SetActive(show);
            if (!show) return;

            marker.position = new Vector3(target.position.x, GroundY + .13f, target.position.z);
            float pulse = .82f + Mathf.Sin(Time.time * 6f) * .07f;
            marker.localScale = Vector3.one * pulse;
        }

        void MoveFriendlySupport(Transform member, Transform assignedReceiver, float homeX, float homeZ, float deltaTime)
        {
            if (!member) return;
            Vector3 destination = new Vector3(homeX, GroundY, homeZ);
            if (flightActive && playerMustReturn && member == assignedReceiver)
            {
                destination.x = Mathf.Clamp(flightTarget.x, -ActiveHalfWidth + .4f, ActiveHalfWidth - .4f);
                destination.z = Mathf.Clamp(flightTarget.z, -CourtHalfLength + .45f, -.42f);
            }

            float partnerSpeed = 5.2f + upgradeLevels[(int)SoloUpgrade.PartnerDrills] * .48f;
            member.position = Vector3.MoveTowards(member.position, destination, partnerSpeed * deltaTime);
        }

        bool TryPartnerReturn()
        {
            if (IsSingles || !partner || !flightActive || !playerMustReturn || shuttle.position.z >= -.15f) return false;

            float partnerReach = 1.5f + upgradeLevels[(int)SoloUpgrade.PartnerDrills] * .1f;
            float partnerDistance = HorizontalDistance(partner.position, shuttle.position);
            float playerReach = 1.7f + upgradeLevels[(int)SoloUpgrade.ExtendedSweetSpot] * .16f + jumpHeight * .5f;
            if (HorizontalDistance(player.position, flightTarget) <= playerReach * .75f) return false;
            bool playerCanReturn = HorizontalDistance(player.position, shuttle.position)
                <= playerReach
                && shuttle.position.y <= GroundY + 2.9f + jumpHeight;
            if (playerCanReturn || shuttle.position.y > GroundY + 2.85f
                || partnerDistance > partnerReach) return false;

            Vector3 target = new Vector3(
                Mathf.Clamp(-rival.position.x * .55f + Random.Range(-.85f, .85f), -ActiveHalfWidth + .25f, ActiveHalfWidth - .25f),
                GroundY + .11f,
                Random.Range(4.25f, 5.85f));
            AeroHitEffect.Spawn(shuttle.position, PlayerShotTint(ShotStyle.Clear), .98f);
            PlayShotAudio(ShotStyle.Clear);
            Launch(shuttle.position, target, Random.Range(1.16f, 1.36f), false, true);
            if (partnerAnimation) partnerAnimation.Swing(false);
            rallyHits++;
            partnerReturns++;
            ShowMessage("Partner return  •  Rally " + rallyHits, .9f);
            return true;
        }

        void UpdateShuttlecock(float deltaTime)
        {
            previousShuttlePosition = shuttle.position;
            flightElapsed += deltaTime;
            float time = Mathf.Min(flightElapsed, flightDuration);
            float progress = flightDuration > .0001f ? Mathf.Clamp01(time / flightDuration) : 1f;
            Vector3 current = flightStart + flightVelocity * time + Vector3.down * (.5f * Gravity * time * time);
            current.y += 4f * flightExtraArcHeight * progress * (1f - progress);
            shuttle.position = current;
            if (flightWasPlayerShot && upgradeLevels[(int)SoloUpgrade.PrismStrings] > 0)
                SetShuttleTrailTint(PlayerShotTint(flightShotStyle));
            Vector3 velocity = flightVelocity + Vector3.down * (Gravity * time);
            if (flightExtraArcHeight > 0f && flightDuration > .0001f)
                velocity.y += 4f * flightExtraArcHeight / flightDuration * (1f - 2f * progress);
            if (velocity.sqrMagnitude > .01f)
            {
                Vector3 direction = velocity.normalized;
                shuttleSpinAngle = Mathf.Repeat(shuttleSpinAngle + shuttleSpinDegreesPerSecond * deltaTime, 360f);
                shuttle.rotation = Quaternion.AngleAxis(shuttleSpinAngle, direction)
                    * Quaternion.FromToRotation(Vector3.up, direction);
            }

            if (CrossedNet(previousShuttlePosition, current, out float netCrossingHeight) && netCrossingHeight < GroundY + NetHeight)
            {
                if (flightWasPlayerShot) AwardRivalPoint("The shuttle clipped the net.");
                else AwardPlayerPoint("Net fault.");
                return;
            }

            if (!playerMustReturn && assignedOpponentReceiver && velocity.y <= 0f
                && current.z > .15f && current.y > GroundY + .2f && current.y <= GroundY + 2.85f
                && HorizontalDistance(assignedOpponentReceiver.position, current) <= RivalReturnReach)
            {
                Transform returner = assignedOpponentReceiver;
                BeginRivalReturn(GetOpponentAnimation(returner));
                return;
            }

            if (flightElapsed < flightDuration) return;
            shuttle.position = flightTarget;
            if (playerMustReturn)
            {
                if (TryPartnerReturn()) return;
                AwardRivalPoint("The shuttle landed before your return.");
                return;
            }

            AwardPlayerPoint("Clean winner.");
        }

        bool TryPlayerShot(ShotStyle style)
        {
            if (!CanPlayerReachShuttle()) return false;

            if (style == ShotStyle.Smash && jumpHeight < .8f)
                return false;

            Vector3 target = ChooseAutomaticShotTarget(style);
            // Clears trade arrival time for a higher, deeper arc; drives reach
            // the mid-court lane sooner with a flatter flight.
            float duration = style == ShotStyle.Clear ? 1.58f
                           : style == ShotStyle.Drop ? 1.27f
                           : style == ShotStyle.Drive ? 1.22f
                           : .83f;
            AeroHitEffect.Spawn(shuttle.position, PlayerShotTint(style), style == ShotStyle.Smash ? 1.55f : 1f);
            PlayShotAudio(style);
            TriggerShotRumble(style);
            Launch(shuttle.position, target, duration, false, true, style);
            if (playerAnimation) playerAnimation.Swing(style == ShotStyle.Smash);
            rallyHits++;
            playerReturns++;
            if (style == ShotStyle.Smash) smashesHit++;
            string hit = style == ShotStyle.Clear ? "Aqua clear"
                       : style == ShotStyle.Drop ? "Feather drop"
                       : style == ShotStyle.Drive ? "Glass drive" : "Sky smash";
            ShowMessage(hit + "  •  Rally " + rallyHits, .85f);
            return true;
        }

        bool CanPlayerReachShuttle()
        {
            if (!shuttle || shuttle.position.z >= -.15f) return false;
            return HorizontalDistance(player.position, shuttle.position) <= PlayerShotReach
                && shuttle.position.y <= GroundY + 2.9f + jumpHeight;
        }

        void TryPlayerServe()
        {
            if (!playerServeReady) return;

            ShotStyle style = CurrentShotStyle();
            if (style == ShotStyle.Smash) style = ShotStyle.Drive;

            Vector3 start = PlayerServePosition();
            Vector3 target = ServiceTarget();
            const float duration = 1f;
            AeroHitEffect.Spawn(start, PlayerShotTint(style), style == ShotStyle.Smash ? 1.55f : 1f);
            PlayShotAudio(style);
            TriggerShotRumble(style);
            Launch(start, target, duration, false, true, style, ServeExtraArcHeight);
            if (playerAnimation) playerAnimation.Swing(style == ShotStyle.Smash);
            rallyHits++;
            if (style == ShotStyle.Smash) smashesHit++;
            string hit = style == ShotStyle.Clear ? "Aqua clear"
                       : style == ShotStyle.Drop ? "Feather drop"
                       : style == ShotStyle.Drive ? "Glass drive" : "Sky smash";
            ShowMessage(hit + " serve  •  Rally " + rallyHits, .95f);
        }

        Vector3 PlayerServePosition()
        {
            // The player's world position already includes jumpHeight.
            return player.position + Vector3.up * .8f + player.right * .18f;
        }

        Vector3 ChooseAutomaticShotTarget(ShotStyle style)
        {
            float targetZ = style == ShotStyle.Clear ? CourtHalfLength - .55f
                : style == ShotStyle.Drop ? 2.25f
                : style == ShotStyle.Drive ? 3.75f : 4.65f;
            float leftX = -ActiveHalfWidth * .76f;
            float rightX = ActiveHalfWidth * .76f;
            float leftSpace = GetNearestOpponentDistance(new Vector3(leftX, GroundY, targetZ));
            float rightSpace = GetNearestOpponentDistance(new Vector3(rightX, GroundY, targetZ));
            float crossCourtBias = Mathf.Clamp(player.position.x / ActiveHalfWidth, -1f, 1f) * .7f;
            leftSpace += Mathf.Max(0f, crossCourtBias);
            rightSpace += Mathf.Max(0f, -crossCourtBias);
            bool sendLeft = leftSpace > rightSpace
                || (Mathf.Approximately(leftSpace, rightSpace) && (playerReturns & 1) == 0);

            float targetX;
            if (style == ShotStyle.Drive)
                targetX = IsSingles ? rival.position.x * .55f : 0f;
            else
                targetX = sendLeft ? leftX : rightX;

            targetX += Random.Range(-.12f, .12f);
            return new Vector3(Mathf.Clamp(targetX, -ActiveHalfWidth + .25f, ActiveHalfWidth - .25f),
                GroundY + .11f, targetZ);
        }

        float GetNearestOpponentDistance(Vector3 target)
        {
            float nearest = HorizontalDistance(rival.position, target);
            if (!IsSingles)
            {
                nearest = Mathf.Min(nearest, HorizontalDistance(rivalPartner.position, target));
            }
            return nearest;
        }

        Vector3 ServiceTarget()
        {
            return new Vector3(-GetServiceCourtWorldX(true, playerScore), GroundY + .11f, 3.9f);
        }

        void BeginServe()
        {
            servePending = false;
            rallyHits = 0;
            bool playerServing = playerServesNext;
            playerVelocity = Vector3.zero;
            jumpHeight = 0f;
            jumpVelocity = 0f;
            if (playerServing)
            {
                float serverX = GetServiceCourtWorldX(true, playerScore);
                player.position = new Vector3(serverX, GroundY, -4.65f);
                rival.position = new Vector3(-serverX, GroundY, 4.65f);
                if (!IsSingles)
                {
                    partner.position = new Vector3(-serverX, GroundY, -2.35f);
                    rivalPartner.position = new Vector3(serverX, GroundY, 3.15f);
                }
            }
            else
            {
                float serverX = GetServiceCourtWorldX(false, rivalScore);
                rival.position = new Vector3(serverX, GroundY, 4.65f);
                player.position = new Vector3(-serverX, GroundY, -4.65f);
                if (!IsSingles)
                {
                    rivalPartner.position = new Vector3(-serverX, GroundY, 3.15f);
                    partner.position = new Vector3(serverX, GroundY, -2.35f);
                }
            }
            if (playerServing)
            {
                playerServeReady = true;
                shuttleTrail.emitting = false;
                shuttleTrail.Clear();
                shuttle.position = PlayerServePosition();
                shuttle.up = Vector3.up;
                ShowMessage("Your serve  ·  " + GetServiceCourtName(playerScore) + " court  ·  serve diagonally", 2.2f);
                return;
            }

            playerServeReady = false;
            Vector3 start = rival.position + Vector3.up * .8f;
            Vector3 target = new Vector3(-GetServiceCourtWorldX(false, rivalScore), GroundY + .11f, -3.9f);
            AeroHitEffect.Spawn(start, new Color(.42f, .96f, 1f), .9f);
            PlayShotAudio(ShotStyle.Clear);
            Launch(start, target, 1f, true, false, ShotStyle.Clear, ServeExtraArcHeight);
            if (rivalAnimation) rivalAnimation.Swing(false);
            ShowMessage("Return the serve.", 1.1f);
        }

        float GetServiceCourtWorldX(bool nearSide, int serverScore)
        {
            // Odd points are served from the server's left court; even points from the right.
            bool serverLeft = (serverScore & 1) == 1;
            float worldSign = nearSide ? (serverLeft ? -1f : 1f) : (serverLeft ? 1f : -1f);
            return worldSign * 1.3f;
        }

        string GetServiceCourtName(int serverScore)
        {
            return (serverScore & 1) == 1 ? "LEFT" : "RIGHT";
        }

        void BeginRivalReturn(AeroPlayerAnimation returnerAnimation)
        {
            ShotStyle style = ChooseRivalShot();
            float targetZ = style == ShotStyle.Drop ? Random.Range(-2.35f, -1.5f)
                         : style == ShotStyle.Drive ? Random.Range(-4.15f, -3.15f)
                         : Random.Range(-5.8f, -4.9f);
            float leftCoverage = IsSingles ? Mathf.Abs(player.position.x + ActiveHalfWidth * .76f)
                : Mathf.Min(Mathf.Abs(player.position.x + 2.2f), Mathf.Abs(partner.position.x + 2.2f));
            float rightCoverage = IsSingles ? Mathf.Abs(player.position.x - ActiveHalfWidth * .76f)
                : Mathf.Min(Mathf.Abs(player.position.x - 2.2f), Mathf.Abs(partner.position.x - 2.2f));
            bool aimLeft = leftCoverage > rightCoverage || (Mathf.Approximately(leftCoverage, rightCoverage) && Random.value < .5f);
            bool aimAtPlayer = style == ShotStyle.Smash || Random.value < .35f;
            float inaccuracy = matchDifficulty == MatchDifficulty.Relaxed ? .72f
                : matchDifficulty == MatchDifficulty.Elite ? .36f : .52f;
            float targetX = aimAtPlayer ? player.position.x + Random.Range(-inaccuracy, inaccuracy)
                : (aimLeft ? -ActiveHalfWidth * .76f : ActiveHalfWidth * .76f) + Random.Range(-inaccuracy, inaccuracy);
            if (aimAtPlayer && style != ShotStyle.Drop)
                targetZ = Mathf.Clamp(player.position.z + Random.Range(-.5f, .5f), -5.9f, -2.9f);
            Vector3 start = shuttle.position;
            Vector3 target = new Vector3(Mathf.Clamp(targetX, -ActiveHalfWidth + .25f, ActiveHalfWidth - .25f), GroundY + .11f, targetZ);
            AeroHitEffect.Spawn(start, ShotTint(style), style == ShotStyle.Smash ? 1.55f : style == ShotStyle.Drive ? 1.08f : .95f);
            PlayShotAudio(style);
            float duration = style == ShotStyle.Drop ? Random.Range(1.62f, 1.74f)
                           : style == ShotStyle.Smash ? 1f
                           : style == ShotStyle.Drive ? Random.Range(1.27f, 1.36f)
                           : Random.Range(1.56f, 1.66f);
            Launch(start, target, duration, true, false, style);
            if (returnerAnimation) returnerAnimation.Swing(style == ShotStyle.Smash);
            rallyHits++;
            string shotName = style == ShotStyle.Drop ? "feather drop"
                            : style == ShotStyle.Drive ? "glass drive"
                            : style == ShotStyle.Smash ? "sky smash" : "aqua clear";
            ShowMessage("Rival " + shotName + "  •  Rally " + rallyHits, .9f);
        }

        ShotStyle ChooseRivalShot()
        {
            float smashChance = matchDifficulty == MatchDifficulty.Relaxed ? .18f
                : matchDifficulty == MatchDifficulty.Elite ? .5f : .38f;
            // Let clear-height returns create more visible attacking chances while
            // keeping the smash gated to a genuinely high shuttle.
            if (shuttle && shuttle.position.y >= GroundY + 1.65f && Random.value < smashChance)
                return ShotStyle.Smash;

            float dropChance = rallyHits >= 3 ? .38f : .2f;
            float roll = Random.value;
            if (roll < dropChance) return ShotStyle.Drop;
            if (roll < dropChance + .32f) return ShotStyle.Drive;
            return ShotStyle.Clear;
        }

        string DifficultyPaceSummary()
        {
            string name = matchDifficulty.ToString().ToUpperInvariant();
            string pace = matchDifficulty == MatchDifficulty.Relaxed ? "SLOW"
                : matchDifficulty == MatchDifficulty.Elite ? "FAST" : "BALANCED";
            int speedLevel = (int)matchDifficulty + 1;
            string pips = new string('●', speedLevel) + new string('○', 3 - speedLevel);
            return name + " · " + pace + " PACE · " + pips;
        }

        void Launch(Vector3 start, Vector3 target, float duration, bool receiverIsPlayer, bool playerShot,
            ShotStyle style = ShotStyle.Clear, float extraArcHeight = 0f)
        {
            playerServeReady = false;
            flightStart = start;
            flightTarget = target;
            assignedOpponentReceiver = receiverIsPlayer ? null : ChooseClosestOpponent();
            assignedFriendlyReceiver = null;
            // Keep rally tempo symmetric: the same difficulty pace applies to
            // every side and preserves each shot's relative duration.
            duration *= MatchShotPaceMultiplier;
            if (playerShot)
                duration *= Mathf.Lerp(1f, .875f, upgradeLevels[(int)SoloUpgrade.PrismStrings] / (float)MaxUpgradeLevel);
            flightDuration = duration;
            flightElapsed = 0f;
            flightExtraArcHeight = Mathf.Max(0f, extraArcHeight);
            playerMustReturn = receiverIsPlayer;
            flightWasPlayerShot = playerShot;
            flightShotStyle = style;
            shuttleSpinDegreesPerSecond = style == ShotStyle.Smash ? 1440f
                : style == ShotStyle.Drive ? 960f
                : style == ShotStyle.Drop ? 300f : 540f;
            shuttleSpinAngle = 0f;
            flightActive = true;
            float verticalSpeed = (target.y - start.y + .5f * Gravity * duration * duration) / duration;
            flightVelocity = new Vector3((target.x - start.x) / duration, verticalSpeed, (target.z - start.z) / duration);
            previousShuttlePosition = start;
            shuttleTrail.emitting = false;
            shuttle.position = start;
            shuttle.up = flightVelocity.normalized;
            shuttleTrail.Clear();
            shuttleTrail.emitting = true;
            SetShuttleTrailTint(playerShot ? PlayerShotTint(style) : ShotTint(style));
            float shake = style == ShotStyle.Smash ? .075f
                        : style == ShotStyle.Drive ? .043f
                        : style == ShotStyle.Drop ? .028f : .018f;
            TriggerCameraShake(shake);
        }

        void AwardPlayerPoint(string result)
        {
            playerScore++;
            playerServesNext = true;
            PlayAudioClip(playerPointAudioClip);
            TriggerControllerRumble(.42f, .7f, .2f);
            CelebratePoint(new Color(.36f, 1f, .82f));
            bool finishedMatch = IsMatchComplete(out bool won);
            string score = playerScore + " — " + rivalScore;
            FinishPoint((finishedMatch ? "Match point won  " : "Point  ") + score + "  " + result, finishedMatch, won);
        }

        void AwardRivalPoint(string result)
        {
            rivalScore++;
            playerServesNext = false;
            PlayAudioClip(rivalPointAudioClip);
            TriggerControllerRumble(.2f, .42f, .17f);
            CelebratePoint(new Color(1f, .54f, .69f));
            bool finishedMatch = IsMatchComplete(out bool won);
            FinishPoint((finishedMatch ? "Match point lost  " : "Point  ") + playerScore + " — " + rivalScore + "  " + result,
                finishedMatch, won);
        }

        void CelebratePoint(Color color)
        {
            scorePulseStart = Time.unscaledTime;
            scorePulseColor = color;
            float rallyBonus = Mathf.Clamp01(rallyHits / 7f);
            AeroHitEffect.Spawn(shuttle.position + Vector3.up * .12f, color, Mathf.Lerp(1.1f, 1.8f, rallyBonus));
            TriggerCameraShake(.08f + .045f * rallyBonus);
        }

        void TriggerCameraShake(float strength)
        {
            if (!courtCamera) return;
            cameraShakeStrength = Mathf.Max(cameraShakeStrength, strength);
            cameraShakeRemaining = CameraShakeDuration;
        }

        void UpdateCameraFeedback(float deltaTime)
        {
            if (!courtCamera) return;
            Camera camera = courtCamera.GetComponent<Camera>();
            if (camera)
            {
                float targetFieldOfView = courtLevelView ? (titleScreenActive ? 55f : 76f) : 44f;
                camera.fieldOfView = Mathf.MoveTowards(camera.fieldOfView, targetFieldOfView, deltaTime * 90f);
            }
            if (!isPaused && deltaTime > 0f)
            {
                cameraRestPosition = Vector3.SmoothDamp(cameraRestPosition, CameraTargetPosition(), ref cameraFollowVelocity,
                    .2f, 10f, deltaTime);
                cameraLookRestPosition = Vector3.SmoothDamp(cameraLookRestPosition, CameraLookTarget(),
                    ref cameraLookFollowVelocity, .15f, 80f, deltaTime);
                courtCamera.position = cameraRestPosition;
                courtCamera.LookAt(cameraLookRestPosition);
            }
            if (cameraShakeRemaining <= 0f)
            {
                courtCamera.position = cameraRestPosition;
                cameraShakeStrength = 0f;
                return;
            }

            cameraShakeRemaining = Mathf.Max(0f, cameraShakeRemaining - deltaTime);
            float envelope = cameraShakeStrength * (cameraShakeRemaining / CameraShakeDuration);
            float phase = Time.unscaledTime * 68f;
            Vector3 offset = courtCamera.right * Mathf.Sin(phase)
                           + courtCamera.up * Mathf.Sin(phase * 1.31f);
            courtCamera.position = cameraRestPosition + offset * envelope;
        }

        bool IsMatchComplete(out bool won)
        {
            int highScore = Mathf.Max(playerScore, rivalScore);
            int lead = Mathf.Abs(playerScore - rivalScore);
            int cap = GetMatchScoreCap();
            won = playerScore > rivalScore;
            return highScore >= cap || (highScore >= pointsToWin && lead >= 2);
        }

        void FinishPoint(string result, bool endMatch = false, bool won = false)
        {
            longestRallyHits = Mathf.Max(longestRallyHits, rallyHits);
            flightActive = false;
            shotInputBuffered = false;
            assignedOpponentReceiver = null;
            assignedFriendlyReceiver = null;
            playerMustReturn = false;
            shuttleTrail.emitting = false;
            shuttleTrail.Clear();
            shuttle.position = new Vector3(0f, GroundY + .25f, 0f);
            shuttle.rotation = Quaternion.identity;
            shuttleSpinAngle = 0f;
            servePending = !endMatch;
            serveDelay = endMatch ? 0f : 1.45f;
            ShowMessage(result, 1.45f);
            if (endMatch)
            {
                matchComplete = true;
                matchWon = won;
                matchEndSelection = 0;
                runEndOpenedFrame = Time.frameCount;
                matchEndInputFrame = runEndOpenedFrame;
                return;
            }
        }

        void StartNewMatch()
        {
            ResetMatchState();
            BeginServe();
        }

        void ResetMatchState()
        {
            isPaused = false;
            Time.timeScale = 1f;
            if (rallyAudio) rallyAudio.Stop();
            playerScore = 0;
            rivalScore = 0;
            rallyHits = 0;
            longestRallyHits = 0;
            smashesHit = 0;
            playerReturns = 0;
            partnerReturns = 0;
            dashUses = 0;
            nextUpgradeScore = UpgradeScoreInterval;
            System.Array.Clear(upgradeLevels, 0, upgradeLevels.Length);
            matchComplete = false;
            matchWon = false;
            matchEndSelection = 0;
            matchEndInputFrame = -1;
            playerServesNext = true;
            playerServeReady = false;
            cameraShakeRemaining = 0f;
            cameraShakeStrength = 0f;
            upgradeDraftActive = false;
            servePending = false;
            flightActive = false;
            shotInputBuffered = false;
            assignedOpponentReceiver = null;
            assignedFriendlyReceiver = null;
            playerMustReturn = false;
            isDashing = false;
            dashTime = 0f;
            dashRecoveryTime = 0f;
            dashCooldown = 0f;
            playerVelocity = Vector3.zero;
            lastMovementDirection = CameraForwardOnCourt();
            jumpHeight = 0f;
            jumpVelocity = 0f;
            friendlyHomeSide = -1f;
            messageDelay = 0f;
            player.position = new Vector3(0f, GroundY, -4.6f);
            partner.position = new Vector3(-1.3f, GroundY, -2.25f);
            rival.position = new Vector3(0f, GroundY, 4.6f);
            rivalPartner.position = new Vector3(0f, GroundY, 3.25f);
            cameraFollowVelocity = Vector3.zero;
            cameraRestPosition = CameraTargetPosition();
            cameraLookFollowVelocity = Vector3.zero;
            cameraLookRestPosition = CameraLookTarget();
            if (courtCamera)
            {
                courtCamera.position = cameraRestPosition;
                courtCamera.LookAt(cameraLookRestPosition);
            }
            if (playerAnimation) playerAnimation.ResetMotion();
            if (partnerAnimation) partnerAnimation.ResetMotion();
            if (rivalAnimation) rivalAnimation.ResetMotion();
            if (rivalPartnerAnimation) rivalPartnerAnimation.ResetMotion();
            if (dashTrail)
            {
                dashTrail.Clear();
                dashTrail.emitting = false;
            }
            if (shuttleTrail)
            {
                shuttleTrail.emitting = false;
                shuttleTrail.Clear();
            }
            if (landingMarker) landingMarker.gameObject.SetActive(false);
            if (playerMarker) playerMarker.gameObject.SetActive(false);
            UpdateAIReceiverMarkers();
        }

        void ReturnToTitle()
        {
            ResetMatchState();
            titleScreenActive = true;
            titleMenuPage = TitleMenuPage.Home;
            titleMenuSelection = 0;
            UpdateTitleScreen();
        }

        void SetPaused(bool paused)
        {
            isPaused = paused;
            if (paused) pauseMenuSelection = 0;
            Time.timeScale = paused ? 0f : 1f;
            if (rallyAudio)
            {
                if (paused) rallyAudio.Pause();
                else rallyAudio.UnPause();
            }
        }

        void HandlePauseMenuInput()
        {
            Gamepad gamepad = Gamepad.current;
            ReadMenuNavigation(gamepad, out bool up, out bool down, out bool left, out bool right);
            if (up) pauseMenuSelection = (pauseMenuSelection + 2) % 3;
            else if (down) pauseMenuSelection = (pauseMenuSelection + 1) % 3;

            bool confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
                || (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame);
            bool back = Input.GetKeyDown(KeyCode.Escape)
                || (gamepad != null && gamepad.buttonEast.wasPressedThisFrame);
            if (back)
            {
                SetPaused(false);
                return;
            }
            if (confirm) ActivatePauseMenuOption(pauseMenuSelection);
        }

        void ActivatePauseMenuOption(int option)
        {
            if (option == 0) SetPaused(false);
            else if (option == 1) StartNewMatch();
            else ReturnToTitle();
        }

        void BeginUpgradeDraft()
        {
            var candidates = new List<SoloUpgrade>(upgradeLevels.Length);
            for (int i = 0; i < upgradeLevels.Length; i++)
                if (upgradeLevels[i] < MaxUpgradeLevel) candidates.Add((SoloUpgrade)i);

            upgradeOfferCount = Mathf.Min(upgradeOffers.Length, candidates.Count);
            if (upgradeOfferCount == 0) return;

            for (int i = 0; i < upgradeOfferCount; i++)
            {
                int choice = Random.Range(0, candidates.Count);
                upgradeOffers[i] = candidates[choice];
                candidates.RemoveAt(choice);
            }

            selectedUpgrade = 0;
            upgradeOpenedFrame = Time.frameCount;
            upgradeInputFrame = upgradeOpenedFrame;
            upgradeDraftActive = true;
            servePending = false;
        }

        void HandleUpgradeInput()
        {
            if (upgradeInputFrame == Time.frameCount) return;
            upgradeInputFrame = Time.frameCount;

            int keyboardChoice = Input.GetKeyDown(KeyCode.Alpha1) ? 0
                : Input.GetKeyDown(KeyCode.Alpha2) ? 1
                : Input.GetKeyDown(KeyCode.Alpha3) ? 2 : -1;
            if (keyboardChoice >= 0 && keyboardChoice < upgradeOfferCount)
            {
                ChooseUpgrade(keyboardChoice);
                return;
            }

            Gamepad gamepad = Gamepad.current;
            ReadMenuNavigation(gamepad, out bool up, out bool down, out bool left, out bool right);
            bool confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
                || (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame);
            if (left) selectedUpgrade = (selectedUpgrade + upgradeOfferCount - 1) % upgradeOfferCount;
            else if (right) selectedUpgrade = (selectedUpgrade + 1) % upgradeOfferCount;
            else if (confirm) ChooseUpgrade(selectedUpgrade);
        }

        void ChooseUpgrade(int offerIndex)
        {
            if (!upgradeDraftActive || offerIndex < 0 || offerIndex >= upgradeOfferCount) return;
            SoloUpgrade upgrade = upgradeOffers[offerIndex];
            upgradeLevels[(int)upgrade]++;
            upgradeDraftActive = false;
            servePending = true;
            serveDelay = .65f;
            ShowMessage(UpgradeNames[(int)upgrade] + " upgraded  •  Level " + upgradeLevels[(int)upgrade], 1.2f);
        }

        void ShowMessage(string text, float duration)
        {
            message = text;
            messageDelay = duration;
        }

        void TriggerShotRumble(ShotStyle style)
        {
            float low = style == ShotStyle.Smash ? .48f
                : style == ShotStyle.Drive ? .32f
                : style == ShotStyle.Drop ? .16f : .24f;
            float high = style == ShotStyle.Smash ? .9f
                : style == ShotStyle.Drive ? .58f
                : style == ShotStyle.Drop ? .3f : .42f;
            float duration = style == ShotStyle.Smash ? .2f
                : style == ShotStyle.Drive ? .14f : .11f;
            TriggerControllerRumble(low, high, duration);
        }

        void TriggerControllerRumble(float low, float high, float duration)
        {
            Gamepad gamepad = Gamepad.current;
            if (gamepad == null || duration <= 0f) return;

            if (rumblingGamepad != gamepad)
            {
                StopControllerRumble();
                rumblingGamepad = gamepad;
            }

            controllerRumbleLow = Mathf.Max(controllerRumbleLow, Mathf.Clamp01(low));
            controllerRumbleHigh = Mathf.Max(controllerRumbleHigh, Mathf.Clamp01(high));
            controllerRumbleRemaining = Mathf.Max(controllerRumbleRemaining, duration);
            rumblingGamepad.SetMotorSpeeds(controllerRumbleLow, controllerRumbleHigh);
        }

        void UpdateControllerRumble(float deltaTime)
        {
            if (rumblingGamepad == null) return;
            if (!rumblingGamepad.added || rumblingGamepad != Gamepad.current)
            {
                StopControllerRumble();
                return;
            }

            controllerRumbleRemaining = Mathf.Max(0f, controllerRumbleRemaining - deltaTime);
            if (controllerRumbleRemaining <= 0f) StopControllerRumble();
        }

        void StopControllerRumble()
        {
            if (rumblingGamepad != null && rumblingGamepad.added)
                rumblingGamepad.SetMotorSpeeds(0f, 0f);
            rumblingGamepad = null;
            controllerRumbleRemaining = 0f;
            controllerRumbleLow = 0f;
            controllerRumbleHigh = 0f;
        }

        bool IsShotInput()
        {
            return Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)
                || Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.E)
                || Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.R)
                || IsGamepadShotInput();
        }

        bool IsMouseShotInput()
        {
            return Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1);
        }

        bool IsGamepadShotInput()
        {
            Gamepad gamepad = Gamepad.current;
            return gamepad != null && (gamepad.leftShoulder.wasPressedThisFrame
                || gamepad.buttonWest.wasPressedThisFrame || gamepad.buttonEast.wasPressedThisFrame
                || gamepad.buttonNorth.wasPressedThisFrame);
        }

        bool MouseIsOverHud()
        {
            Vector3 mouse = Input.mousePosition;
            return (showControls ? ControlsPanelRect : CompactControlsPanelRect).Contains(new Vector2(mouse.x, Screen.height - mouse.y));
        }

        ShotStyle CurrentShotStyle()
        {
            Gamepad gamepad = Gamepad.current;
            if (Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(1)
                || (gamepad != null && gamepad.buttonWest.wasPressedThisFrame)) return ShotStyle.Drop;
            if (Input.GetKeyDown(KeyCode.F) || (gamepad != null && gamepad.buttonEast.wasPressedThisFrame)) return ShotStyle.Drive;
            if (Input.GetKeyDown(KeyCode.R) || (gamepad != null && gamepad.buttonNorth.wasPressedThisFrame)) return ShotStyle.Smash;
            if (Input.GetKeyDown(KeyCode.Q) || Input.GetMouseButtonDown(0)
                || (gamepad != null && gamepad.leftShoulder.wasPressedThisFrame)) return ShotStyle.Clear;
            return ShotStyle.Clear;
        }

        Color ShotTint(ShotStyle style)
        {
            if (style == ShotStyle.Drop) return new Color(.57f, 1f, .8f);
            if (style == ShotStyle.Drive) return new Color(1f, .52f, .72f);
            if (style == ShotStyle.Smash) return new Color(1f, .84f, .48f);
            return new Color(.34f, .97f, 1f);
        }

        Color PlayerShotTint(ShotStyle style)
        {
            int level = upgradeLevels[(int)SoloUpgrade.PrismStrings];
            Color shotColor = ShotTint(style);
            if (level <= 0) return shotColor;

            float hue = Mathf.Repeat(Time.time * .22f + (int)style * .21f, 1f);
            Color pearlColor = Color.HSVToRGB(hue, .42f, 1f);
            return Color.Lerp(shotColor, pearlColor, level / (float)MaxUpgradeLevel * .72f);
        }

        void SetShuttleTrailTint(Color tint)
        {
            shuttleTrail.startColor = new Color(tint.r, tint.g, tint.b, .82f);
            shuttleTrail.endColor = new Color(tint.r, tint.g, tint.b, 0f);
        }

        void CreateShuttlecock()
        {
            var root = new GameObject("Generated shuttlecock");
            ownedObjects.Add(root);
            shuttle = root.transform;
            var body = new GameObject("Scaled shuttle body").transform;
            body.SetParent(shuttle, false);
            // Keep the shuttle readable at the close following-camera distance
            // without letting its broad feather skirt obscure the player.
            body.localScale = Vector3.one * .28f;
            Mesh featherMesh = BuildFeathers();
            ownedObjects.Add(featherMesh);
            Shader featherShader = Resources.Load<Shader>("ShuttleFeather");
            shuttleMaterial = CreateMaterial("Frutiger/Shuttle Feather", new Color(.88f, .99f, 1f), .3f, .35f, featherShader);
            corkMaterial = CreateMaterial("Universal Render Pipeline/Lit", new Color(.96f, .81f, .62f), .25f, .05f);
            bandMaterial = CreateMaterial("Universal Render Pipeline/Lit", new Color(.1f, .79f, .89f), .5f, .75f);

            var skirt = new GameObject("Generated feather skirt");
            skirt.transform.SetParent(body, false);
            skirt.AddComponent<MeshFilter>().sharedMesh = featherMesh;
            var skirtRenderer = skirt.AddComponent<MeshRenderer>();
            skirtRenderer.sharedMaterial = shuttleMaterial;
            skirtRenderer.shadowCastingMode = ShadowCastingMode.Off;

            var cork = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cork.name = "Generated shuttle cork";
            Destroy(cork.GetComponent<Collider>());
            cork.transform.SetParent(body, false);
            cork.transform.localPosition = Vector3.zero;
            cork.transform.localScale = new Vector3(.13f, .17f, .13f);
            cork.GetComponent<Renderer>().sharedMaterial = corkMaterial;

            var band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            band.name = "Aqua cork band";
            Destroy(band.GetComponent<Collider>());
            band.transform.SetParent(body, false);
            band.transform.localPosition = new Vector3(0f, -.105f, 0f);
            band.transform.localScale = new Vector3(.072f, .025f, .072f);
            band.GetComponent<Renderer>().sharedMaterial = bandMaterial;

            trailMaterial = CreateTrailMaterial();
            shuttleTrail = root.AddComponent<TrailRenderer>();
            shuttleTrail.time = .24f;
            shuttleTrail.minVertexDistance = .09f;
            shuttleTrail.startWidth = .075f;
            shuttleTrail.endWidth = .005f;
            shuttleTrail.startColor = new Color(.33f, .98f, 1f, .72f);
            shuttleTrail.endColor = new Color(.35f, .94f, 1f, 0f);
            shuttleTrail.sharedMaterial = trailMaterial;
            shuttleTrail.shadowCastingMode = ShadowCastingMode.Off;
            shuttleTrail.receiveShadows = false;
            shuttleTrail.emitting = false;
        }

        void CreateLandingMarker()
        {
            var marker = new GameObject("Predicted shuttle landing marker");
            ownedObjects.Add(marker);
            landingMarker = marker.transform;
            landingMarker.position = new Vector3(0f, GroundY + .12f, 0f);

            landingMarkerMesh = BuildLandingMarkerMesh();
            ownedObjects.Add(landingMarkerMesh);
            marker.AddComponent<MeshFilter>().sharedMesh = landingMarkerMesh;
            landingMarkerRenderer = marker.AddComponent<MeshRenderer>();
            landingMarkerRenderer.sharedMaterial = CreateMaterial("Universal Render Pipeline/Lit", new Color(.36f, .96f, 1f), .82f, .4f);
            landingMarkerRenderer.shadowCastingMode = ShadowCastingMode.Off;
            landingMarkerRenderer.receiveShadows = false;
            marker.SetActive(false);
        }

        void CreateDashTrail()
        {
            var anchor = new GameObject("Dash trail anchor").transform;
            anchor.SetParent(player, false);
            anchor.localPosition = Vector3.up * .92f;

            dashTrail = anchor.gameObject.AddComponent<TrailRenderer>();
            dashTrail.time = .24f;
            dashTrail.minVertexDistance = .035f;
            dashTrail.startWidth = .38f;
            dashTrail.endWidth = .012f;
            dashTrail.startColor = new Color(.66f, 1f, 1f, .88f);
            dashTrail.endColor = new Color(.27f, .88f, 1f, 0f);
            dashTrail.sharedMaterial = trailMaterial;
            dashTrail.alignment = LineAlignment.View;
            dashTrail.textureMode = LineTextureMode.Stretch;
            dashTrail.shadowCastingMode = ShadowCastingMode.Off;
            dashTrail.receiveShadows = false;
            dashTrail.emitting = false;
        }

        Material CreateTrailMaterial()
        {
            Shader shader = Resources.Load<Shader>("AeroTrail");
            if (shader) return CreateMaterial("Frutiger/Aero Trail", Color.white, 0f, 0f, shader);

            Debug.LogWarning("The Aero trail shader is missing; using the particle shader.");
            var material = CreateMaterial("Universal Render Pipeline/Particles/Unlit", Color.white, 0f, 0f);
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
            if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            return material;
        }

        void UpdateLandingMarker()
        {
            bool show = flightActive && playerMustReturn;
            if (landingMarker.gameObject.activeSelf != show) landingMarker.gameObject.SetActive(show);
            if (!show) return;

            landingMarker.position = new Vector3(flightTarget.x, GroundY + .12f, flightTarget.z);
            float timeToLanding = Mathf.Max(0f, flightDuration - flightElapsed);
            float warningLead = 1.35f + upgradeLevels[(int)SoloUpgrade.ShuttleSense] * .16f;
            float urgency = Mathf.InverseLerp(warningLead, .2f, timeToLanding);
            float pulse = Mathf.Sin(Time.time * Mathf.Lerp(1.35f, 3.2f, urgency) * Mathf.PI * 2f) * .5f + .5f;
            float scale = Mathf.Lerp(.93f, 1.08f, pulse) * Mathf.Lerp(1f, 1.1f, urgency);
            landingMarker.localScale = Vector3.one * scale;

            Color aqua = new Color(.3f, .98f, 1f);
            Color coral = new Color(1f, .53f, .43f);
            Color tint = flightShotStyle == ShotStyle.Smash
                ? ShotTint(ShotStyle.Smash)
                : Color.Lerp(aqua, coral, urgency * .72f);
            float brightness = Mathf.Lerp(.65f, 1f, urgency) * Mathf.Lerp(.82f, 1.12f, pulse);
            landingMarkerProperties.Clear();
            landingMarkerProperties.SetColor(BaseColorId, tint * brightness);
            landingMarkerProperties.SetColor(ColorId, tint * brightness);
            landingMarkerProperties.SetColor(EmissionColorId, tint * Mathf.Lerp(.55f, 1.5f, urgency) * pulse);
            landingMarkerRenderer.SetPropertyBlock(landingMarkerProperties);
        }

        static Mesh BuildLandingMarkerMesh()
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            AddSegmentedRing(vertices, triangles, .82f, .76f, 12, .12f);
            AddSegmentedRing(vertices, triangles, .46f, .42f, 8, .2f);

            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI * .5f;
                AddSegment(vertices, triangles, .98f, .76f, angle - .045f, angle + .045f);
            }

            int first = vertices.Count;
            vertices.Add(new Vector3(0f, 0f, .14f));
            vertices.Add(new Vector3(.11f, 0f, 0f));
            vertices.Add(new Vector3(0f, 0f, -.14f));
            vertices.Add(new Vector3(-.11f, 0f, 0f));
            triangles.Add(first); triangles.Add(first + 1); triangles.Add(first + 2);
            triangles.Add(first); triangles.Add(first + 2); triangles.Add(first + 3);

            var mesh = new Mesh { name = "Generated shuttle landing reticle" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        static void AddSegmentedRing(List<Vector3> vertices, List<int> triangles, float outerRadius, float innerRadius, int count, float gap)
        {
            float segmentAngle = Mathf.PI * 2f / count;
            for (int i = 0; i < count; i++)
            {
                float start = i * segmentAngle + gap * .5f;
                float end = (i + 1) * segmentAngle - gap * .5f;
                AddSegment(vertices, triangles, outerRadius, innerRadius, start, end);
            }
        }

        static void AddSegment(List<Vector3> vertices, List<int> triangles, float outerRadius, float innerRadius, float start, float end)
        {
            int first = vertices.Count;
            vertices.Add(Polar(outerRadius, start));
            vertices.Add(Polar(outerRadius, end));
            vertices.Add(Polar(innerRadius, end));
            vertices.Add(Polar(innerRadius, start));
            triangles.Add(first); triangles.Add(first + 2); triangles.Add(first + 1);
            triangles.Add(first); triangles.Add(first + 3); triangles.Add(first + 2);
        }

        static Vector3 Polar(float radius, float angle)
        {
            return new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        }

        Mesh BuildFeathers()
        {
            const int featherCount = 8;
            var vertices = new List<Vector3>(featherCount * 6);
            var colors = new List<Color>(featherCount * 6);
            var normals = new List<Vector3>(featherCount * 6);
            var triangles = new List<int>(featherCount * 24);
            float[] heights = { -.12f, -.34f, -.62f };
            float[] radii = { .055f, .17f, .325f };
            float[] widths = { .028f, .064f, .082f };
            Color baseColor = new Color(.22f, .85f, .96f);
            Color tipColor = new Color(.97f, 1f, 1f);

            for (int feather = 0; feather < featherCount; feather++)
            {
                float angle = feather * Mathf.PI * 2f / featherCount;
                Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 tangent = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                Vector3 faceNormal = tangent;
                int first = vertices.Count;
                for (int row = 0; row < 3; row++)
                {
                    Vector3 center = radial * radii[row];
                    vertices.Add(new Vector3(center.x - tangent.x * widths[row], heights[row], center.z - tangent.z * widths[row]));
                    vertices.Add(new Vector3(center.x + tangent.x * widths[row], heights[row], center.z + tangent.z * widths[row]));
                    Color color = Color.Lerp(baseColor, tipColor, row * .5f);
                    colors.Add(color); colors.Add(color);
                    normals.Add(faceNormal); normals.Add(faceNormal);
                }
                for (int row = 0; row < 2; row++)
                {
                    int left = first + row * 2, right = left + 1, nextLeft = left + 2, nextRight = left + 3;
                    AddDoubleSidedQuad(triangles, left, right, nextRight, nextLeft);
                }
            }

            var mesh = new Mesh { name = "Generated badminton shuttle feathers" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }

        static void AddDoubleSidedQuad(List<int> triangles, int a, int b, int c, int d)
        {
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
            triangles.Add(a); triangles.Add(c); triangles.Add(d);
            triangles.Add(c); triangles.Add(b); triangles.Add(a);
            triangles.Add(d); triangles.Add(c); triangles.Add(a);
        }

        Material CreateMaterial(string shaderName, Color color, float smoothness, float emission, Shader explicitShader = null)
        {
            Shader shader = explicitShader ? explicitShader : AeroRuntimeShaderLibrary.Resolve(shaderName);
            var material = new Material(shader) { name = "Rally " + ColorUtility.ToHtmlStringRGBA(color) };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color); else material.color = color;
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * emission);
            }
            ownedObjects.Add(material);
            return material;
        }

        void OnGUI()
        {
            if (scoreStyle == null)
            {
                scoreStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                messageStyle = new GUIStyle(scoreStyle) { fontSize = 18, wordWrap = true };
                scoreTeamStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
                upgradeButtonStyle = new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold };
                Color actionButtonText = new Color(.84f, .98f, 1f);
                upgradeButtonStyle.normal.textColor = actionButtonText;
                upgradeButtonStyle.hover.textColor = actionButtonText;
                upgradeButtonStyle.active.textColor = actionButtonText;
                upgradeButtonStyle.focused.textColor = actionButtonText;
                upgradeDescriptionStyle = new GUIStyle(labelStyle)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.UpperLeft,
                    wordWrap = true
                };
                upgradeChipStyle = new GUIStyle(labelStyle)
                {
                    fontSize = 10,
                    alignment = TextAnchor.MiddleCenter
                };
                hintStyle = new GUIStyle(labelStyle) { fontSize = 12, alignment = TextAnchor.MiddleLeft };
                titleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 56,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                titleEyebrowStyle = new GUIStyle(labelStyle)
                {
                    fontSize = 12,
                    alignment = TextAnchor.MiddleCenter
                };
                titleSubtitleStyle = new GUIStyle(labelStyle)
                {
                    fontSize = 24,
                    alignment = TextAnchor.MiddleCenter
                };
                titleBodyStyle = new GUIStyle(labelStyle)
                {
                    fontSize = 15,
                    alignment = TextAnchor.MiddleCenter
                };
                titleButtonStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 17,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                titleButtonStyle.normal.background = Texture2D.whiteTexture;
                titleButtonStyle.hover.background = Texture2D.whiteTexture;
                titleButtonStyle.active.background = Texture2D.whiteTexture;
                scoreStyle.normal.textColor = Color.white;
                messageStyle.normal.textColor = Color.white;
                labelStyle.normal.textColor = new Color(.82f, .98f, 1f);
                upgradeDescriptionStyle.normal.textColor = new Color(.82f, .98f, 1f);
                hintStyle.normal.textColor = new Color(.68f, .89f, .93f);
                upgradeChipStyle.normal.textColor = Color.white;
                titleStyle.normal.textColor = Color.white;
                titleEyebrowStyle.normal.textColor = new Color(.47f, 1f, .94f);
                titleSubtitleStyle.normal.textColor = new Color(.49f, 1f, .94f);
                titleBodyStyle.normal.textColor = new Color(.78f, .95f, .98f);
                titleButtonStyle.normal.textColor = new Color(.02f, .18f, .2f);
                titleButtonStyle.hover.textColor = new Color(.02f, .18f, .2f);
                titleButtonStyle.active.textColor = new Color(.02f, .18f, .2f);
            }

            Color previous = GUI.color;
            if (titleScreenActive)
            {
                DrawTitleScreen(Gamepad.current != null);
                GUI.color = previous;
                return;
            }

            bool controllerConnected = Gamepad.current != null;
            if (showControls)
            {
                DrawGlassPanel(ControlsPanelRect, new Color(.035f, .19f, .25f, .94f), new Color(.01f, .065f, .12f, .95f));
                GUI.color = new Color(.49f, 1f, .94f);
                GUI.Label(new Rect(28f, 22f, 298f, 24f), "FRUTIGER BADMINTON", labelStyle);
                GUI.color = new Color(.67f, .86f, .9f);
                GUI.Label(new Rect(28f, 46f, 298f, 20f), ControlsHudTitle(controllerConnected), hintStyle);
                GUI.Label(new Rect(28f, 72f, 66f, 22f), "MOVE", hintStyle);
                GUI.Label(new Rect(104f, 72f, 220f, 22f), controllerConnected ? "Left stick / D-pad" : "WASD / arrows", labelStyle);
                GUI.Label(new Rect(28f, 94f, 78f, 22f), "POSITION", hintStyle);
                GUI.Label(new Rect(112f, 94f, 212f, 22f), "Move to open lanes", labelStyle);
                GUI.Label(new Rect(28f, 116f, 66f, 22f), "MOVE+", hintStyle);
                GUI.Label(new Rect(104f, 116f, 220f, 22f), controllerConnected ? "A jump   ·   RB dash" : "Space jump   ·   Shift dash", hintStyle);
                GUI.Label(new Rect(28f, 138f, 66f, 22f), "SHOTS", hintStyle);
                DrawShotControlRow(104f, 138f, 220f,
                    controllerConnected ? "LB clear" : "Q/LMB clear", ShotStyle.Clear,
                    controllerConnected ? "X drop" : "E/RMB drop", ShotStyle.Drop);
                DrawShotControlRow(104f, 156f, 220f,
                    controllerConnected ? "B drive" : "F drive", ShotStyle.Drive,
                    controllerConnected ? "Y smash" : "R smash", ShotStyle.Smash);
                GUI.Label(new Rect(104f, 174f, 220f, 18f), "High + deep  ·  Soft + short", hintStyle);
                GUI.Label(new Rect(104f, 192f, 220f, 18f), "Fast + flat  ·  Jump first", hintStyle);
                GUI.color = RallyGuidanceColor();
                GUI.Label(new Rect(28f, 214f, 298f, 22f), RallyGuidance(false), labelStyle);
                DrawShotBufferMeter(new Rect(28f, 236f, 298f, 5f));
                GUI.color = new Color(.64f, .84f, .88f);
                GUI.Label(new Rect(28f, 242f, 298f, 18f), "FIRST TO " + pointsToWin + "  ·  WIN BY 2", hintStyle);
                GUI.Label(new Rect(28f, 260f, 298f, 18f), "ODD LEFT  ·  EVEN RIGHT", hintStyle);

                float dashDuration = Mathf.Max(.55f, 1.05f - upgradeLevels[(int)SoloUpgrade.TurboDash] * .1f);
                float dashReady = 1f - Mathf.Clamp01(dashCooldown / dashDuration);
                GUI.Label(new Rect(28f, 278f, 160f, 22f), controllerConnected ? "RB  AERO DASH" : "SHIFT  AERO DASH", labelStyle);
                GUI.Label(new Rect(190f, 278f, 136f, 22f), dashCooldown <= 0f ? "READY" : "RECHARGING", hintStyle);
                GUI.color = new Color(.04f, .18f, .23f, .95f);
                GUI.DrawTexture(new Rect(28f, 303f, 298f, 8f), Texture2D.whiteTexture);
                GUI.color = Color.Lerp(new Color(1f, .56f, .53f), new Color(.3f, 1f, .82f), dashReady);
                GUI.DrawTexture(new Rect(28f, 303f, 298f * dashReady, 8f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(28f, 318f, 298f, 20f), controllerConnected ? "START  PAUSE   /   A SELECT" : "ESC  PAUSE   /   ENTER SELECT", hintStyle);
            }
            else DrawCompactControls(controllerConnected);

            float scorePulse = Mathf.Clamp01(1f - (Time.unscaledTime - scorePulseStart) / .72f);
            Color scorePanel = Color.Lerp(new Color(.02f, .23f, .29f, .9f),
                new Color(scorePulseColor.r * .34f, scorePulseColor.g * .34f, scorePulseColor.b * .34f, .98f), scorePulse);
            float scoreLeft = Mathf.Max(16f, Screen.width - 388f);
            bool playerServing = playerServesNext;
            Color scoreTop = new Color(Mathf.Min(1f, scorePanel.r + .05f), Mathf.Min(1f, scorePanel.g + .08f),
                Mathf.Min(1f, scorePanel.b + .08f), scorePanel.a);
            DrawGlassPanel(new Rect(scoreLeft, 16f, 372f, 76f), scoreTop, scorePanel);
            GUI.color = new Color(.45f, 1f, .91f);
            GUI.Label(new Rect(scoreLeft + 18f, 18f, 128f, 20f),
                playerServing ? "AQUA  ·  SERVING" : "AQUA  ·  YOU", scoreTeamStyle);
            GUI.color = Color.Lerp(Color.white, scorePulseColor, scorePulse * .48f);
            scoreStyle.fontSize = 21 + Mathf.RoundToInt(4f * scorePulse);
            GUI.Label(new Rect(scoreLeft + 21f, 36f, 122f, 30f), playerScore.ToString(), scoreStyle);
            GUI.Label(new Rect(scoreLeft + 145f, 34f, 82f, 32f), "—", scoreStyle);
            GUI.Label(new Rect(scoreLeft + 229f, 36f, 122f, 30f), rivalScore.ToString(), scoreStyle);
            scoreStyle.fontSize = 21;
            GUI.color = new Color(1f, .67f, .74f);
            GUI.Label(new Rect(scoreLeft + 226f, 18f, 128f, 20f),
                !playerServing ? "CORAL  ·  SERVING" : "CORAL  ·  AI", scoreTeamStyle);
            GUI.color = new Color(.74f, .91f, .94f);
            string serverCourt = playerServing ? GetServiceCourtName(playerScore) : GetServiceCourtName(rivalScore);
            GUI.Label(new Rect(scoreLeft + 12f, 64f, 348f, 20f),
                MatchHudSummary() + "   ·   SERVE " + serverCourt, scoreTeamStyle);
            GUI.color = Color.white;

            if (matchComplete) DrawMatchEnd(controllerConnected);
            else if (upgradeDraftActive) DrawUpgradeDraft(controllerConnected);
            else if (isPaused) DrawPauseMenu(controllerConnected);

            if (!matchComplete && !upgradeDraftActive && !isPaused && messageDelay > 0f)
            {
                float panelWidth = Mathf.Max(1f, Mathf.Min(620f, Screen.width - 32f));
                float textWidth = Mathf.Max(1f, panelWidth - 32f);
                float textHeight = messageStyle.CalcHeight(new GUIContent(message), textWidth);
                float panelHeight = Mathf.Max(48f, textHeight + 20f);
                float panelLeft = (Screen.width - panelWidth) * .5f;
                float messageTop = Mathf.Max(16f, Screen.height - panelHeight - 24f);
                DrawGlassPanel(new Rect(panelLeft, messageTop, panelWidth, panelHeight),
                    new Color(.045f, .24f, .29f, .9f), new Color(.01f, .09f, .15f, .92f));
                GUI.color = Color.white;
                GUI.Label(new Rect(panelLeft + 16f, messageTop + 10f, textWidth, panelHeight - 20f), message, messageStyle);
            }
            GUI.color = previous;
        }

        string RallyGuidance(bool compact)
        {
            if (playerServeReady) return compact ? "YOUR SERVE · TAP SHOT" : "SERVE  ·  Tap a shot";
            if (flightActive && playerMustReturn && CanPlayerReachShuttle())
            {
                if (flightShotStyle == ShotStyle.Smash)
                {
                    if (shotInputBuffered && bufferedShotStyle == ShotStyle.Smash && jumpHeight < .8f)
                        return compact ? "SMASH IN · JUMP · HIT NOW" : "SMASH INBOUND  ·  Jump, then hit now";

                    return compact ? "SMASH IN · HIT NOW" : "SMASH INBOUND  ·  Hit now";
                }
                if (!shotInputBuffered)
                    return compact ? "HIT NOW · SHOT" : "HIT WINDOW  ·  Tap a shot";
            }
            if (shotInputBuffered)
            {
                if (bufferedShotStyle == ShotStyle.Smash && jumpHeight < .8f)
                    return compact ? "SMASH READY · JUMP" : "JUMP NOW · SMASH READY";

                string shot = bufferedShotStyle == ShotStyle.Clear ? "CLEAR"
                    : bufferedShotStyle == ShotStyle.Drop ? "DROP"
                    : bufferedShotStyle == ShotStyle.Drive ? "DRIVE" : "SMASH";
                string direction = BufferedReturnDirection();
                string movement = direction == "HOLD"
                    ? (compact ? "HOLD" : "HOLD POSITION")
                    : (compact ? "GO " + direction : "MOVE " + direction);
                return movement + " · " + shot + " READY";
            }
            if (flightActive && playerMustReturn && flightShotStyle == ShotStyle.Smash)
            {
                string direction = BufferedReturnDirection();
                if (direction == "HOLD")
                    return compact ? "SMASH IN · HOLD · TAP SHOT" : "SMASH INBOUND  ·  Hold, tap a shot";

                return compact ? "SMASH IN · GO " + direction + " · TAP SHOT"
                    : "SMASH INBOUND  ·  Move " + direction + "  ·  Tap shot";
            }
            if (servePending || !flightActive)
                return playerServesNext ? (compact ? "SERVE NEXT" : "READY  ·  Serve next")
                    : (compact ? "RECEIVE NEXT" : "READY  ·  Receive next");
            if (!playerMustReturn) return compact ? "TO RIVALS" : "SHOT AWAY  ·  Recover";
            if (assignedFriendlyReceiver) return compact ? "TEAMMATE" : "TEAMMATE COVERING  ·  Be ready";
            string returnDirection = BufferedReturnDirection();
            if (returnDirection == "HOLD")
                return compact ? "HOLD · TAP SHOT" : "HOLD POSITION  ·  Buffer a shot";

            string returnMovement = compact ? "GO " + returnDirection : "MOVE " + returnDirection;
            return compact ? returnMovement + " · RETURN" : returnMovement + " · Reach the ring";
        }

        Color RallyGuidanceColor()
        {
            if (shotInputBuffered) return Color.Lerp(ShotTint(bufferedShotStyle), Color.white, .12f);
            if (flightActive && playerMustReturn && flightShotStyle == ShotStyle.Smash)
                return ShotTint(ShotStyle.Smash);
            if (flightActive && playerMustReturn && CanPlayerReachShuttle()) return new Color(1f, .62f, .57f);
            return new Color(.78f, .95f, .97f);
        }

        void DrawShotControlRow(float x, float y, float width,
            string firstLabel, ShotStyle firstStyle, string secondLabel, ShotStyle secondStyle)
        {
            float columnWidth = width * .5f;
            DrawShotControl(new Rect(x, y, columnWidth, 20f), firstLabel, firstStyle);
            DrawShotControl(new Rect(x + columnWidth, y, columnWidth, 20f), secondLabel, secondStyle);
        }

        void DrawShotControl(Rect rect, string label, ShotStyle style)
        {
            GUI.color = ShotTint(style);
            GUI.DrawTexture(new Rect(rect.x, rect.y + 7f, 6f, 6f), Texture2D.whiteTexture);
            GUI.Label(new Rect(rect.x + 11f, rect.y, rect.width - 11f, rect.height), label, hintStyle);
            GUI.color = Color.white;
        }

        string BufferedReturnDirection()
        {
            Vector3 toLanding = flightTarget - player.position;
            toLanding.y = 0f;
            if (toLanding.sqrMagnitude < .49f) return "HOLD";

            Vector3 forward = CameraForwardOnCourt();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            float lateral = Vector3.Dot(toLanding, right);
            float depth = Vector3.Dot(toLanding, forward);
            if (Mathf.Abs(lateral) > Mathf.Abs(depth)) return lateral > 0f ? "RIGHT" : "LEFT";
            return depth > 0f ? "IN" : "BACK";
        }

        string BufferedReturnTimeoutMessage()
        {
            if (bufferedShotStyle == ShotStyle.Smash && jumpHeight < .8f)
                return "Jump before a smash.";

            switch (BufferedReturnDirection())
            {
                case "LEFT": return "Move left to reach the shuttle.";
                case "RIGHT": return "Move right to reach the shuttle.";
                case "IN": return "Move in to reach the shuttle.";
                case "BACK": return "Move back to reach the shuttle.";
                default: return "Hold position and time your return.";
            }
        }

        string MatchHudSummary()
        {
            return (IsSingles ? "SINGLES" : "DOUBLES") + "  /  FIRST TO " + pointsToWin + "  /  " + matchDifficulty.ToString().ToUpperInvariant();
        }

        string ControlsHudTitle(bool controllerConnected)
        {
            string format = IsSingles ? "SINGLES" : "DOUBLES";
            string hideKey = controllerConnected ? "SELECT: HIDE" : "F1: HIDE";
            return format + "  ·  " + matchDifficulty.ToString().ToUpperInvariant() + "  ·  " + hideKey;
        }

        int GetMatchScoreCap()
        {
            return pointsToWin == 21 ? 30 : pointsToWin == 15 ? 17 : 13;
        }

        void DrawCompactControls(bool controllerConnected)
        {
            DrawGlassPanel(CompactControlsPanelRect, new Color(.035f, .19f, .25f, .94f), new Color(.01f, .065f, .12f, .95f));
            GUI.color = new Color(.49f, 1f, .94f);
            GUI.Label(new Rect(28f, 20f, 276f, 22f), "RALLY", titleEyebrowStyle);
            GUI.color = RallyGuidanceColor();
            GUI.Label(new Rect(28f, 40f, 276f, 23f), RallyGuidance(true), labelStyle);
            DrawShotBufferMeter(new Rect(28f, 64f, 276f, 4f));
            DrawShotControlRow(28f, 72f, 276f,
                controllerConnected ? "LB clear" : "Q/LMB clear", ShotStyle.Clear,
                controllerConnected ? "X drop" : "E/RMB drop", ShotStyle.Drop);
            DrawShotControlRow(28f, 91f, 276f,
                controllerConnected ? "B drive" : "F drive", ShotStyle.Drive,
                controllerConnected ? "Y smash" : "R smash", ShotStyle.Smash);
            GUI.color = new Color(.68f, .89f, .93f);
            GUI.Label(new Rect(28f, 111f, 276f, 18f), controllerConnected
                ? "STICK MOVE · A JUMP · RB DASH"
                : "WASD MOVE · SPACE JUMP · SHIFT DASH", hintStyle);
            bool dashReady = dashCooldown <= 0f;
            GUI.color = dashReady ? new Color(.58f, 1f, .84f) : new Color(.94f, .79f, .68f);
            string dashCue = (controllerConnected ? "RB " : "SHIFT ") + (dashReady ? "READY" : "CHARGING")
                + (controllerConnected ? " · SELECT GUIDE · START PAUSE" : " · F1 GUIDE · ESC PAUSE");
            GUI.Label(new Rect(28f, 129f, 276f, 18f), dashCue, hintStyle);
            GUI.color = Color.white;
        }

        void DrawShotBufferMeter(Rect rect)
        {
            if (Event.current.type != EventType.Repaint) return;

            Color previous = GUI.color;
            GUI.color = shotInputBuffered
                ? new Color(.015f, .07f, .11f, .96f)
                : new Color(.28f, .7f, .76f, .28f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);

            if (shotInputBuffered)
            {
                float remaining = Mathf.Clamp01(shotInputBufferRemaining / ActiveShotInputBufferDuration);
                float fillWidth = rect.width * remaining;
                float urgency = 1f - Mathf.Clamp01(shotInputBufferRemaining / .25f);
                float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 18f);
                Color shotTint = ShotTint(bufferedShotStyle);
                GUI.color = Color.Lerp(shotTint, Color.white, urgency * (.1f + pulse * .28f));
                GUI.DrawTexture(new Rect(rect.x, rect.y, fillWidth, rect.height), Texture2D.whiteTexture);

                if (urgency > 0f && fillWidth > 2f)
                {
                    float markerWidth = Mathf.Min(3f, fillWidth);
                    GUI.color = new Color(1f, 1f, 1f, urgency * (.32f + pulse * .5f));
                    GUI.DrawTexture(new Rect(rect.x + fillWidth - markerWidth, rect.y, markerWidth, rect.height), Texture2D.whiteTexture);
                }
            }
            GUI.color = previous;
        }

        void DrawRunBuild()
        {
            GUI.color = new Color(.68f, .91f, .95f);
            GUI.Label(new Rect(28f, 300f, 298f, 18f), "RUN BUILD", hintStyle);

            const float chipWidth = 94f;
            const float chipHeight = 22f;
            const float gapX = 8f;
            const float gapY = 3f;
            for (int i = 0; i < upgradeLevels.Length; i++)
            {
                int level = upgradeLevels[i];
                int column = i % 3;
                int row = i / 3;
                float x = 28f + column * (chipWidth + gapX);
                float y = 320f + row * (chipHeight + gapY);
                Color idle = new Color(.045f, .18f, .22f, .76f);
                Color active = Color.Lerp(new Color(.1f, .34f, .39f, .93f), new Color(.19f, .62f, .63f, .98f), level / (float)MaxUpgradeLevel);
                GUI.color = level > 0 ? active : idle;
                GUI.Box(new Rect(x, y, chipWidth, chipHeight), GUIContent.none);
                GUI.color = level > 0 ? new Color(.84f, 1f, .96f) : new Color(.52f, .71f, .74f);
                GUI.Label(new Rect(x + 2f, y, chipWidth - 4f, chipHeight), UpgradeShortNames[i] + "  " + level, upgradeChipStyle);
            }
            GUI.color = Color.white;
        }

        void DrawTitleScreen(bool controllerConnected)
        {
            Color previous = GUI.color;
            Matrix4x4 previousMatrix = GUI.matrix;
            // Keep the complete layout visible in smaller windows while retaining the same
            // coordinate system for IMGUI drawing and mouse hit testing.
            float scale = Mathf.Min(1f, Mathf.Min(Screen.width / 1128f, Screen.height / 684f));
            scale = Mathf.Max(scale, .01f);
            float viewWidth = Screen.width / scale;
            float viewHeight = Screen.height / scale;
            GUI.matrix = previousMatrix * Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            GUI.color = new Color(.015f, .075f, .16f, .2f);
            GUI.DrawTexture(new Rect(0f, 0f, viewWidth, viewHeight), Texture2D.whiteTexture);

            float panelWidth = Mathf.Min(1080f, viewWidth - 48f);
            float panelHeight = Mathf.Min(620f, viewHeight - 64f);
            float left = (viewWidth - panelWidth) * .5f;
            float top = (viewHeight - panelHeight) * .5f;
            float mainWidth = (panelWidth - 20f) * .58f;
            float sideWidth = panelWidth - mainWidth - 20f;
            titleStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(mainWidth * .09f), 36, 56);
            Rect mainPanel = new Rect(left, top, mainWidth, panelHeight);
            Rect sidePanel = new Rect(left + mainWidth + 20f, top, sideWidth, panelHeight);

            DrawGlassPanel(mainPanel, new Color(.045f, .25f, .32f, .94f), new Color(.012f, .075f, .14f, .95f));
            DrawGlassPanel(sidePanel, new Color(.08f, .33f, .39f, .90f), new Color(.02f, .12f, .19f, .92f));

            GUI.color = new Color(.48f, 1f, .94f);
            GUI.Label(new Rect(mainPanel.x + 36f, top + 28f, mainWidth - 72f, 22f),
                "ABOVE THE CLOUDLINE  /  ARCADE BADMINTON", titleEyebrowStyle);
            GUI.color = Color.white;
            GUI.Label(new Rect(mainPanel.x + 30f, top + 62f, mainWidth - 60f, 64f), "FRUTIGER", titleStyle);
            GUI.color = new Color(.49f, 1f, .94f);
            GUI.Label(new Rect(mainPanel.x + 36f, top + 122f, mainWidth - 72f, 36f), "BADMINTON", titleSubtitleStyle);
            GUI.color = new Color(.82f, .96f, .99f);
            GUI.Label(new Rect(mainPanel.x + 36f, top + 170f, mainWidth - 72f, 26f),
                "Own the flight. Build the rally.", titleBodyStyle);
            GUI.color = new Color(.27f, .7f, .78f, .72f);
            GUI.DrawTexture(new Rect(mainPanel.x + 36f, top + 215f, mainWidth - 72f, 1f), Texture2D.whiteTexture);

            if (titleMenuPage == TitleMenuPage.Home)
            {
                GUI.color = new Color(.58f, .86f, .91f);
                GUI.Label(new Rect(mainPanel.x + 36f, top + 232f, mainWidth - 72f, 24f), "STEP ON COURT", hintStyle);
                float buttonWidth = mainWidth - 72f;
                if (DrawTitleButton(new Rect(mainPanel.x + 36f, top + 266f, buttonWidth, 60f), "PLAY " + (IsSingles ? "SINGLES" : "DOUBLES"), titleMenuSelection == 0))
                    StartRally();

                float smallWidth = (buttonWidth - 12f) * .5f;
                if (DrawTitleButton(new Rect(mainPanel.x + 36f, top + 340f, smallWidth, 52f), "MATCH SETUP", titleMenuSelection == 1))
                {
                    titleMenuPage = TitleMenuPage.MatchSetup;
                    titleMenuSelection = 0;
                }
                if (DrawTitleButton(new Rect(mainPanel.x + 36f + smallWidth + 12f, top + 340f, smallWidth, 52f), "HOW TO PLAY", titleMenuSelection == 2))
                {
                    titleMenuPage = TitleMenuPage.Controls;
                    titleMenuSelection = 0;
                }
                if (DrawTitleButton(new Rect(mainPanel.x + 36f, top + 406f, smallWidth, 48f), "SETTINGS", titleMenuSelection == 3))
                {
                    titleMenuPage = TitleMenuPage.Settings;
                    titleMenuSelection = 0;
                }
                if (DrawTitleButton(new Rect(mainPanel.x + 36f + smallWidth + 12f, top + 406f, smallWidth, 48f), "EXIT GAME", titleMenuSelection == 4))
                    Application.Quit();

                GUI.color = new Color(.64f, .86f, .9f);
                GUI.Label(new Rect(mainPanel.x + 36f, top + panelHeight - 52f, buttonWidth, 24f),
                    controllerConnected ? "STICK / D-PAD NAVIGATE     A SELECT" : "ARROWS / WASD NAVIGATE     ENTER SELECT",
                    hintStyle);
            }
            else if (titleMenuPage == TitleMenuPage.Controls)
            {
                GUI.color = Color.white;
                GUI.Label(new Rect(mainPanel.x + 36f, top + 238f, mainWidth - 72f, 34f), "RALLY CONTROLS", titleSubtitleStyle);
                string move = controllerConnected ? "LEFT STICK / D-PAD     MOVE" : "WASD / ARROWS     MOVE";
                string jump = controllerConnected ? "A     JUMP" : "SPACE     JUMP";
                string dash = controllerConnected ? "RB     AERO DASH" : "SHIFT     AERO DASH";
                string clear = controllerConnected ? "LB     CLEAR" : "Q / LEFT CLICK     CLEAR";
                string drop = controllerConnected ? "X     DROP" : "E / RIGHT CLICK     DROP";
                string drive = controllerConnected ? "B     DRIVE" : "F     DRIVE";
                string smash = controllerConnected ? "Y     AIR SMASH" : "R     AIR SMASH";
                string[] controls =
                {
                    move,
                    jump + "      " + dash,
                    "MOVE TO OPEN LANES  ·  SHOTS AUTO-PLACE",
                    "RING = REACH  ·  GOLD = RIVAL SMASH  ·  TAP TO BUFFER",
                    clear + "  ·  HIGH + DEEP",
                    drop + "  ·  SOFT + SHORT",
                    drive + "  ·  FAST + FLAT",
                    smash + "  ·  JUMP FIRST"
                };
                for (int i = 0; i < controls.Length; i++)
                {
                    GUI.color = i >= 4 ? ShotTint((ShotStyle)(i - 4)) : new Color(.66f, .91f, .94f);
                    GUI.Label(new Rect(mainPanel.x + 40f, top + 277f + i * 26f, mainWidth - 80f, 25f), controls[i], labelStyle);
                }
                GUI.color = new Color(.69f, .92f, .95f);
                GUI.Label(new Rect(mainPanel.x + 40f, top + 484f, mainWidth - 80f, 20f),
                    "FIRST TO " + pointsToWin + "  ·  WIN BY TWO", hintStyle);
                GUI.Label(new Rect(mainPanel.x + 40f, top + 504f, mainWidth - 80f, 20f),
                    "RALLY WINNER SERVES  ·  ODD LEFT  ·  EVEN RIGHT", hintStyle);
                if (DrawTitleButton(new Rect(mainPanel.x + 36f, top + 532f, mainWidth - 72f, 44f), "BACK TO MENU", true))
                {
                    titleMenuPage = TitleMenuPage.Home;
                    titleMenuSelection = 0;
                }
            }
            else if (titleMenuPage == TitleMenuPage.MatchSetup)
            {
                GUI.color = Color.white;
                GUI.Label(new Rect(mainPanel.x + 36f, top + 238f, mainWidth - 72f, 34f), "MATCH SETUP", titleSubtitleStyle);
                float buttonWidth = mainWidth - 72f;
                string mode = IsSingles ? "MODE     SINGLES  ·  1 VS 1" : "MODE     DOUBLES  ·  2 VS 2";
                string difficulty = "AI LEVEL     " + DifficultyPaceSummary();
                string scoring = pointsToWin == 11 ? "POINTS     QUICK · FIRST TO 11" : "POINTS     FIRST TO " + pointsToWin;
                if (DrawTitleButton(new Rect(mainPanel.x + 36f, top + 282f, buttonWidth, 50f), mode, titleMenuSelection == 0))
                    ToggleMatchOption(0);
                if (DrawTitleButton(new Rect(mainPanel.x + 36f, top + 344f, buttonWidth, 50f), difficulty, titleMenuSelection == 1))
                    ToggleMatchOption(1);
                if (DrawTitleButton(new Rect(mainPanel.x + 36f, top + 406f, buttonWidth, 50f), scoring, titleMenuSelection == 2))
                    ToggleMatchOption(2);
                if (DrawTitleButton(new Rect(mainPanel.x + 36f, top + 468f, buttonWidth, 48f), "START MATCH", titleMenuSelection == 3))
                    StartRally();
                if (DrawTitleButton(new Rect(mainPanel.x + 36f, top + 524f, buttonWidth, 44f), "BACK TO MENU", titleMenuSelection == 4))
                {
                    titleMenuPage = TitleMenuPage.Home;
                    titleMenuSelection = 0;
                }
                GUI.color = new Color(.66f, .91f, .94f);
                GUI.Label(new Rect(mainPanel.x + 36f, top + 574f, buttonWidth, 24f), "LEFT / RIGHT TO CHANGE  ·  ENTER / A TO SELECT", hintStyle);
            }
            else
            {
                GUI.color = Color.white;
                GUI.Label(new Rect(mainPanel.x + 36f, top + 238f, mainWidth - 72f, 34f), "SOUND & DISPLAY", titleSubtitleStyle);
                string display = Screen.fullScreen ? "DISPLAY     FULLSCREEN" : "DISPLAY     WINDOWED";
                string cameraView = courtLevelView ? "CAMERA     COURT LEVEL" : "CAMERA     OVERVIEW";
                float buttonWidth = mainWidth - 72f;
                DrawVolumeSetting(new Rect(mainPanel.x + 36f, top + 282f, buttonWidth, 50f), "MUSIC", 0, ref musicVolume);
                DrawVolumeSetting(new Rect(mainPanel.x + 36f, top + 344f, buttonWidth, 50f), "SOUND FX", 1, ref sfxVolume);
                if (DrawTitleButton(new Rect(mainPanel.x + 36f, top + 406f, buttonWidth, 50f), display, titleMenuSelection == 2))
                {
                    titleMenuSelection = 2;
                    ToggleSetting(2);
                }
                if (DrawTitleButton(new Rect(mainPanel.x + 36f, top + 468f, buttonWidth, 50f), cameraView, titleMenuSelection == 3))
                {
                    titleMenuSelection = 3;
                    ToggleSetting(3);
                }
                if (DrawTitleButton(new Rect(mainPanel.x + 36f, top + 530f, buttonWidth, 44f), "BACK TO MENU", titleMenuSelection == 4))
                {
                    titleMenuPage = TitleMenuPage.Home;
                    titleMenuSelection = 0;
                }
                GUI.color = new Color(.66f, .91f, .94f);
                GUI.Label(new Rect(mainPanel.x + 36f, top + 580f, buttonWidth, 24f), "LEFT / RIGHT  ±5%     MOUSE  DRAG TO SET", hintStyle);
            }

            GUI.color = new Color(.48f, 1f, .94f);
            GUI.Label(new Rect(sidePanel.x + 28f, top + 32f, sideWidth - 56f, 22f), "THE AERO COURT", titleEyebrowStyle);
            GUI.color = Color.white;
            GUI.Label(new Rect(sidePanel.x + 24f, top + 76f, sideWidth - 48f, 66f), IsSingles ? "1  ×  1" : "2  ×  2", titleStyle);
            GUI.color = new Color(.82f, .96f, .99f);
            GUI.Label(new Rect(sidePanel.x + 30f, top + 142f, sideWidth - 60f, 30f), IsSingles ? "SINGLES BADMINTON" : "BADMINTON DOUBLES", titleSubtitleStyle);
            GUI.color = new Color(.27f, .7f, .78f, .72f);
            GUI.DrawTexture(new Rect(sidePanel.x + 30f, top + 192f, sideWidth - 60f, 1f), Texture2D.whiteTexture);

            GUI.color = new Color(.64f, .9f, .94f);
            GUI.Label(new Rect(sidePanel.x + 32f, top + 220f, sideWidth - 64f, 30f),
                IsSingles ? "YOU VS ONE RIVAL" : "YOU + PARTNER VS A PAIR", labelStyle);

            GUI.color = new Color(.48f, 1f, .94f);
            GUI.Label(new Rect(sidePanel.x + 32f, top + 282f, sideWidth - 64f, 20f), "RIVAL PACE", titleEyebrowStyle);
            GUI.color = Color.white;
            string pace = matchDifficulty == MatchDifficulty.Relaxed ? "SLOW" : matchDifficulty == MatchDifficulty.Elite ? "FAST" : "BALANCED";
            GUI.Label(new Rect(sidePanel.x + 32f, top + 308f, sideWidth - 64f, 34f),
                matchDifficulty.ToString().ToUpperInvariant() + "  ·  " + pace, titleSubtitleStyle);
            int speedLevel = (int)matchDifficulty + 1;
            float pipGap = 8f;
            float pipWidth = Mathf.Min(34f, (sideWidth - 64f - pipGap * 2f) / 3f);
            for (int i = 0; i < 3; i++)
            {
                GUI.color = i < speedLevel ? new Color(.42f, 1f, .88f, .98f) : new Color(.3f, .62f, .67f, .42f);
                GUI.DrawTexture(new Rect(sidePanel.x + 32f + i * (pipWidth + pipGap), top + 350f, pipWidth, 6f), Texture2D.whiteTexture);
            }

            GUI.color = new Color(.11f, .41f, .5f, .88f);
            GUI.Box(new Rect(sidePanel.x + 28f, top + panelHeight - 104f, sideWidth - 56f, 60f), GUIContent.none);
            GUI.color = new Color(.49f, 1f, .94f);
            GUI.Label(new Rect(sidePanel.x + 38f, top + panelHeight - 94f, sideWidth - 76f, 24f), "FIRST TO " + pointsToWin, titleEyebrowStyle);
            GUI.color = new Color(.8f, .93f, .96f);
            GUI.Label(new Rect(sidePanel.x + 38f, top + panelHeight - 68f, sideWidth - 76f, 24f), "WIN BY TWO", titleBodyStyle);

            GUI.color = new Color(.61f, .82f, .87f);
            GUI.Label(new Rect(left, top - 28f, panelWidth, 22f), "FRUTIGER BADMINTON   /   ABOVE THE CLOUDS", hintStyle);
            GUI.color = previous;
            GUI.matrix = previousMatrix;
        }

        void DrawGlassPanel(Rect rect, Color top, Color bottom)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = GUI.color;
            GUI.color = new Color(.005f, .025f, .045f, .28f);
            GUI.DrawTexture(new Rect(rect.x + 5f, rect.y + 7f, rect.width, rect.height), Texture2D.whiteTexture);

            const int bands = 20;
            float bandHeight = rect.height / bands;
            for (int i = 0; i < bands; i++)
            {
                float inset = i == 0 || i == bands - 1 ? 4f : i == 1 || i == bands - 2 ? 2f : 0f;
                GUI.color = Color.Lerp(top, bottom, i / (float)(bands - 1));
                GUI.DrawTexture(new Rect(rect.x + inset, rect.y + i * bandHeight, rect.width - inset * 2f, bandHeight), Texture2D.whiteTexture);
            }
            GUI.color = new Color(.56f, 1f, .98f, .82f);
            GUI.DrawTexture(new Rect(rect.x + 5f, rect.y + 1f, rect.width - 10f, 2f), Texture2D.whiteTexture);
            GUI.color = new Color(.5f, .9f, .96f, .3f);
            GUI.DrawTexture(new Rect(rect.x, rect.y + 5f, 1f, rect.height - 10f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.xMax - 1f, rect.y + 5f, 1f, rect.height - 10f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.x + 5f, rect.yMax - 1f, rect.width - 10f, 1f), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        bool DrawTitleButton(Rect rect, string label, bool selected)
        {
            bool hovered = rect.Contains(Event.current.mousePosition);
            bool focused = selected || hovered;
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 3.6f);
            if (Event.current.type == EventType.Repaint && focused)
            {
                GUI.color = new Color(.32f, .97f, .91f, selected ? .18f + pulse * .12f : .1f);
                GUI.DrawTexture(new Rect(rect.x - 3f, rect.y - 3f, rect.width + 6f, rect.height + 6f), Texture2D.whiteTexture);
            }
            GUI.color = selected
                ? Color.Lerp(new Color(.32f, .82f, .82f, .98f), new Color(.55f, 1f, .94f, 1f), pulse * .42f)
                : hovered ? new Color(.12f, .39f, .46f, .98f) : new Color(.055f, .25f, .33f, .96f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            if (Event.current.type == EventType.Repaint && focused)
            {
                GUI.color = new Color(.88f, 1f, .98f, selected ? .58f + pulse * .32f : .62f);
                GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(rect.x, rect.yMax - 2f, rect.width, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(rect.x, rect.y, 2f, rect.height), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(rect.xMax - 2f, rect.y, 2f, rect.height), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
            titleButtonStyle.normal.background = null;
            titleButtonStyle.hover.background = null;
            titleButtonStyle.active.background = null;
            Color textColor = selected ? new Color(.015f, .13f, .18f) : new Color(.82f, .97f, .99f);
            titleButtonStyle.normal.textColor = textColor;
            titleButtonStyle.hover.textColor = textColor;
            titleButtonStyle.active.textColor = textColor;
            bool clicked = GUI.Button(rect, label, titleButtonStyle);
            GUI.color = Color.white;
            return clicked;
        }

        void DrawVolumeSetting(Rect rect, string label, int option, ref float volume)
        {
            Rect track = new Rect(rect.x + 102f, rect.y + 20f, Mathf.Max(62f, rect.width - 164f), 10f);
            Rect trackHit = new Rect(track.x - 7f, rect.y + 8f, track.width + 14f, 34f);
            int controlId = GUIUtility.GetControlID(option == 0 ? 41971 : 41972, FocusType.Passive, rect);
            Event currentEvent = Event.current;

            if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0 && rect.Contains(currentEvent.mousePosition))
            {
                titleMenuSelection = option;
                if (trackHit.Contains(currentEvent.mousePosition))
                {
                    GUIUtility.hotControl = controlId;
                    SetVolumeSettingValue(option, Mathf.Clamp01((currentEvent.mousePosition.x - track.x) / track.width));
                }
                currentEvent.Use();
            }
            else if (currentEvent.type == EventType.MouseDrag && GUIUtility.hotControl == controlId)
            {
                SetVolumeSettingValue(option, Mathf.Clamp01((currentEvent.mousePosition.x - track.x) / track.width));
                currentEvent.Use();
            }
            else if (currentEvent.type == EventType.MouseUp && GUIUtility.hotControl == controlId)
            {
                GUIUtility.hotControl = 0;
                currentEvent.Use();
            }

            bool selected = titleMenuSelection == option;
            if (currentEvent.type == EventType.Repaint)
            {
                GUI.color = selected ? new Color(.15f, .66f, .66f, .93f) : new Color(.035f, .18f, .24f, .78f);
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                GUI.color = selected ? new Color(.015f, .13f, .18f) : new Color(.78f, .94f, .96f);
                GUI.Label(new Rect(rect.x + 12f, rect.y, 82f, rect.height), label, labelStyle);

                GUI.color = new Color(.015f, .08f, .12f, .72f);
                GUI.DrawTexture(track, Texture2D.whiteTexture);
                GUI.color = volume > .001f ? new Color(.43f, .99f, .92f) : new Color(.4f, .53f, .56f);
                GUI.DrawTexture(new Rect(track.x, track.y, track.width * volume, track.height), Texture2D.whiteTexture);
                float knobX = track.x + track.width * volume;
                GUI.color = new Color(.85f, 1f, .98f);
                GUI.DrawTexture(new Rect(knobX - 6f, track.y - 4f, 12f, 18f), Texture2D.whiteTexture);
                GUI.color = selected ? new Color(.015f, .13f, .18f) : new Color(.78f, .94f, .96f);
                GUI.Label(new Rect(track.xMax + 10f, rect.y, rect.xMax - track.xMax - 14f, rect.height),
                    Mathf.RoundToInt(volume * 100f) + "%", labelStyle);
                GUI.color = Color.white;
            }
        }

        void SetVolumeSettingValue(int option, float value)
        {
            if (option == 0) SetMusicVolume(value);
            else SetSfxVolume(value);
        }

        bool DrawSelectedMenuButton(Rect rect, string label, bool selected)
        {
            bool hovered = rect.Contains(Event.current.mousePosition);
            bool focused = selected || hovered;
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 3.6f);
            if (Event.current.type == EventType.Repaint && focused)
            {
                GUI.color = new Color(.32f, .97f, .91f, selected ? .18f + pulse * .12f : .1f);
                GUI.DrawTexture(new Rect(rect.x - 3f, rect.y - 3f, rect.width + 6f, rect.height + 6f), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            Color previousBackground = GUI.backgroundColor;
            GUI.backgroundColor = selected
                ? Color.Lerp(new Color(.2f, .68f, .65f), new Color(.38f, .98f, .89f), pulse * .42f)
                : hovered ? new Color(.16f, .48f, .53f) : new Color(.1f, .33f, .4f);
            bool clicked = GUI.Button(rect, label, upgradeButtonStyle);
            GUI.backgroundColor = previousBackground;
            return clicked;
        }

        void DrawPauseMenu(bool controllerConnected)
        {
            float panelWidth = Mathf.Min(480f, Screen.width - 32f);
            float panelHeight = 452f;
            float left = (Screen.width - panelWidth) * .5f;
            float top = (Screen.height - panelHeight) * .5f;
            DrawGlassPanel(new Rect(left, top, panelWidth, panelHeight),
                new Color(.045f, .24f, .3f, .97f), new Color(.012f, .075f, .13f, .97f));
            GUI.color = new Color(.55f, 1f, .92f);
            GUI.Label(new Rect(left + 24f, top + 18f, panelWidth - 48f, 46f), "RALLY PAUSED", scoreStyle);
            GUI.color = Color.white;
            GUI.Label(new Rect(left + 24f, top + 78f, panelWidth - 48f, 28f),
                "Your score stays put while you pause.", hintStyle);
            GUI.color = new Color(.55f, 1f, .92f);
            GUI.Label(new Rect(left + 24f, top + 112f, panelWidth - 48f, 22f), "QUICK RALLY GUIDE", labelStyle);
            GUI.color = new Color(.82f, .96f, .99f);
            GUI.Label(new Rect(left + 24f, top + 140f, panelWidth - 48f, 20f),
                controllerConnected ? "IN RALLY · STICK / D-PAD MOVE  ·  A JUMP" : "IN RALLY · WASD / ARROWS MOVE  ·  SPACE JUMP", hintStyle);
            GUI.Label(new Rect(left + 24f, top + 162f, panelWidth - 48f, 20f),
                controllerConnected ? "IN RALLY · LB CLEAR  ·  X DROP  ·  B DRIVE  ·  Y AIR SMASH" : "IN RALLY · Q CLEAR  ·  E DROP  ·  F DRIVE  ·  R AIR SMASH", hintStyle);
            GUI.color = new Color(1f, .86f, .57f);
            GUI.Label(new Rect(left + 24f, top + 184f, panelWidth - 48f, 20f),
                "WARM RING = IN REACH  ·  GOLD = RIVAL SMASH", hintStyle);
            GUI.color = new Color(.82f, .96f, .99f);
            GUI.Label(new Rect(left + 24f, top + 206f, panelWidth - 48f, 20f),
                "CLEAR HIGH  ·  DROP SHORT  ·  DRIVE FLAT  ·  SMASH IN AIR", hintStyle);
            GUI.Label(new Rect(left + 24f, top + 228f, panelWidth - 48f, 20f),
                "Tap a shot early to buffer it while you move.", hintStyle);
            if (DrawSelectedMenuButton(new Rect(left + 95f, top + 270f, panelWidth - 190f, 42f), "RESUME RALLY", pauseMenuSelection == 0))
            {
                pauseMenuSelection = 0;
                ActivatePauseMenuOption(0);
            }
            if (DrawSelectedMenuButton(new Rect(left + 95f, top + 322f, panelWidth - 190f, 42f), "RESTART MATCH", pauseMenuSelection == 1))
            {
                pauseMenuSelection = 1;
                ActivatePauseMenuOption(1);
            }
            if (DrawSelectedMenuButton(new Rect(left + 95f, top + 374f, panelWidth - 190f, 42f), "TITLE MENU", pauseMenuSelection == 2))
            {
                pauseMenuSelection = 2;
                ActivatePauseMenuOption(2);
            }
            string inputHint = controllerConnected
                ? "STICK / D-PAD CHOOSE  ·  A SELECT  ·  B BACK"
                : "ARROWS / WASD CHOOSE  ·  ENTER SELECT  ·  ESC BACK";
            GUI.Label(new Rect(left + 24f, top + 420f, panelWidth - 48f, 24f), inputHint, hintStyle);
        }

        void DrawMatchEnd(bool controllerConnected)
        {
            if (Time.frameCount > runEndOpenedFrame && matchEndInputFrame != Time.frameCount)
            {
                matchEndInputFrame = Time.frameCount;
                Gamepad gamepad = Gamepad.current;
                ReadMenuNavigation(gamepad, out bool up, out bool down, out bool navLeft, out bool navRight);
                if (navLeft) matchEndSelection = 0;
                else if (navRight) matchEndSelection = 1;

                bool confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
                    || (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame);
                bool back = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.M)
                    || (gamepad != null && gamepad.buttonEast.wasPressedThisFrame);
                if (back)
                {
                    ReturnToTitle();
                    return;
                }
                if (confirm)
                {
                    if (matchEndSelection == 0) StartNewMatch();
                    else ReturnToTitle();
                    return;
                }
            }

            float panelWidth = Mathf.Min(540f, Screen.width - 32f);
            float panelHeight = 430f;
            float left = (Screen.width - panelWidth) * .5f;
            float top = (Screen.height - panelHeight) * .5f;
            DrawGlassPanel(new Rect(left, top, panelWidth, panelHeight),
                new Color(.045f, .24f, .3f, .97f), new Color(.012f, .075f, .13f, .97f));
            GUI.color = matchWon ? new Color(.55f, 1f, .83f) : new Color(1f, .63f, .69f);
            GUI.Label(new Rect(left + 24f, top + 22f, panelWidth - 48f, 46f), matchWon ? "MATCH WON" : "MATCH LOST", scoreStyle);
            GUI.color = Color.white;
            GUI.Label(new Rect(left + 24f, top + 72f, panelWidth - 48f, 40f), (IsSingles ? "SINGLES" : "DOUBLES") + "   " + playerScore + "  —  " + rivalScore, scoreStyle);
            GUI.color = new Color(.68f, .91f, .95f);
            GUI.Label(new Rect(left + 24f, top + 119f, panelWidth - 48f, 20f), "MATCH STATS", hintStyle);

            const float statGap = 8f;
            float statWidth = (panelWidth - 48f - statGap * 3f) / 4f;
            float statTop = top + 145f;
            string[] statNames = { "BEST RALLY", "SMASHES", IsSingles ? "PLAYER RETURNS" : "PARTNER SAVES", "AERO DASHES" };
            int[] statValues = { longestRallyHits, smashesHit, IsSingles ? playerReturns : partnerReturns, dashUses };
            for (int i = 0; i < statNames.Length; i++)
            {
                float x = left + 24f + i * (statWidth + statGap);
                GUI.color = new Color(.06f, .23f, .29f, .96f);
                GUI.Box(new Rect(x, statTop, statWidth, 78f), GUIContent.none);
                GUI.color = new Color(.61f, .91f, .94f);
                GUI.Label(new Rect(x + 4f, statTop + 8f, statWidth - 8f, 20f), statNames[i], scoreTeamStyle);
                GUI.color = Color.white;
                GUI.Label(new Rect(x + 4f, statTop + 30f, statWidth - 8f, 40f), statValues[i].ToString(), scoreStyle);
            }

            GUI.color = new Color(.08f, .27f, .32f, .92f);
            GUI.Box(new Rect(left + 24f, top + 234f, panelWidth - 48f, 48f), GUIContent.none);
            GUI.color = new Color(.82f, .98f, 1f);
            GUI.Label(new Rect(left + 34f, top + 238f, panelWidth - 68f, 40f),
                MatchHudSummary() + "  ·  RALLY WINNER SERVES  ·  ODD LEFT / EVEN RIGHT", upgradeDescriptionStyle);
            GUI.color = Color.white;
            GUI.Label(new Rect(left + 24f, top + 290f, panelWidth - 48f, 22f), "First to " + pointsToWin + "  ·  win by 2  ·  cap " + GetMatchScoreCap(), labelStyle);
            GUI.Label(new Rect(left + 24f, top + 315f, panelWidth - 48f, 22f), "Serve from LEFT on odd points and RIGHT on even points.", hintStyle);
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && Time.frameCount > runEndOpenedFrame;
            float buttonWidth = (panelWidth - 60f) * .5f;
            if (DrawSelectedMenuButton(new Rect(left + 24f, top + 348f, buttonWidth, 42f), "NEW MATCH", matchEndSelection == 0))
            {
                matchEndSelection = 0;
                StartNewMatch();
            }
            if (DrawSelectedMenuButton(new Rect(left + 36f + buttonWidth, top + 348f, buttonWidth, 42f), "TITLE MENU", matchEndSelection == 1))
            {
                matchEndSelection = 1;
                ReturnToTitle();
            }
            GUI.enabled = wasEnabled;
            GUI.Label(new Rect(left + 24f, top + 394f, panelWidth - 48f, 22f),
                controllerConnected ? "LEFT / RIGHT TO CHOOSE  ·  A SELECT  ·  B TITLE MENU" : "ARROWS TO CHOOSE  ·  ENTER SELECT  ·  ESC / M TITLE MENU", hintStyle);
        }

        string RunUpgradeSummary()
        {
            var activeUpgrades = new List<string>();
            for (int i = 0; i < upgradeLevels.Length; i++)
                if (upgradeLevels[i] > 0) activeUpgrades.Add(UpgradeShortNames[i] + " " + upgradeLevels[i]);
            return activeUpgrades.Count == 0
                ? "RUN BUILD  ·  No upgrades"
                : "RUN BUILD  ·  " + string.Join("  ·  ", activeUpgrades);
        }

        void DrawUpgradeDraft(bool controllerConnected)
        {
            HandleUpgradeInput();
            if (!upgradeDraftActive) return;

            float panelWidth = Mathf.Min(900f, Screen.width - 32f);
            float panelHeight = 310f;
            float left = (Screen.width - panelWidth) * .5f;
            float top = (Screen.height - panelHeight) * .5f;
            DrawGlassPanel(new Rect(left, top, panelWidth, panelHeight),
                new Color(.045f, .24f, .3f, .97f), new Color(.012f, .075f, .13f, .97f));
            GUI.color = Color.white;
            GUI.Label(new Rect(left + 20f, top + 16f, panelWidth - 40f, 36f), "RALLY BREAKTHROUGH", scoreStyle);
            GUI.Label(new Rect(left + 20f, top + 54f, panelWidth - 40f, 28f), "Choose one upgrade for this run", labelStyle);

            float gap = 12f;
            float cardWidth = (panelWidth - 40f - gap * (upgradeOfferCount - 1)) / upgradeOfferCount;
            float cardTop = top + 92f;
            float cardHeight = 168f;
            bool wasEnabled = GUI.enabled;
            for (int i = 0; i < upgradeOfferCount; i++)
            {
                SoloUpgrade upgrade = upgradeOffers[i];
                int level = upgradeLevels[(int)upgrade];
                float x = left + 20f + i * (cardWidth + gap);
                GUI.color = i == selectedUpgrade ? new Color(.14f, .53f, .58f, .96f) : new Color(.08f, .28f, .34f, .94f);
                GUI.Box(new Rect(x, cardTop, cardWidth, cardHeight), GUIContent.none);
                GUI.color = Color.white;
                GUI.Label(new Rect(x + 10f, cardTop + 12f, cardWidth - 20f, 28f), (i + 1) + ". " + UpgradeNames[(int)upgrade], labelStyle);
                GUI.Label(new Rect(x + 10f, cardTop + 48f, cardWidth - 20f, 58f), UpgradeDescriptions[(int)upgrade], upgradeDescriptionStyle);
                GUI.Label(new Rect(x + 10f, cardTop + 108f, cardWidth - 20f, 24f), "Level " + (level + 1) + " / " + MaxUpgradeLevel, labelStyle);
                GUI.enabled = wasEnabled && Time.frameCount > upgradeOpenedFrame;
                if (GUI.Button(new Rect(x + 12f, cardTop + 132f, cardWidth - 24f, 28f), "SELECT", upgradeButtonStyle))
                    ChooseUpgrade(i);
                GUI.enabled = wasEnabled;
            }

            GUI.color = Color.white;
            string inputHint = controllerConnected ? "Stick / D-pad to choose  •  A to confirm" : "Arrows + Enter, or press 1, 2, or 3";
            GUI.Label(new Rect(left + 20f, top + 270f, panelWidth - 40f, 24f), inputHint, labelStyle);
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
            foreach (Object owned in ownedObjects)
                if (owned) Destroy(owned);
            foreach (AudioClip clip in ownedAudioClips)
                if (clip) Destroy(clip);
        }

        static bool CrossedNet(Vector3 from, Vector3 to, out float crossingHeight)
        {
            crossingHeight = 0f;
            if (!((from.z < 0f && to.z >= 0f) || (from.z > 0f && to.z <= 0f))) return false;
            float fraction = -from.z / (to.z - from.z);
            crossingHeight = Mathf.Lerp(from.y, to.y, fraction);
            return true;
        }

        static float HorizontalDistance(Vector3 first, Vector3 second)
        {
            float dx = first.x - second.x;
            float dz = first.z - second.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        enum TitleMenuPage { Home, MatchSetup, Controls, Settings }
        enum MenuDirection { None, Up, Down, Left, Right }
        enum MatchMode { Singles, Doubles }
        enum MatchDifficulty { Relaxed, Club, Elite }
        enum SoloUpgrade { AeroLaces, ExtendedSweetSpot, PartnerDrills, TurboDash, ShuttleSense, PrismStrings }
        enum ShotStyle { Clear, Drop, Drive, Smash }
    }
}
