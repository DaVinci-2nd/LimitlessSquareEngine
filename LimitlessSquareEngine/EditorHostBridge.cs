using LimitlessSquareEngine.Engine;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace LimitlessSquareEngine
{
    public static class EditorHostBridge
    {
        private static Func<EditorHostBootstrapInfo>? _bootstrapInfoProvider;
        private static Action<bool>? _setRenderWindowVisible;
        private static Action<int, int>? _setRenderWindowSize;
        private static Action? _requestRenderWindowClose;
        private static Func<bool>? _isRenderWindowAlive;
        private static Action? _runRenderFrame;
        private static Action<string>? _reloadSceneById;
        private static Action<string>? _removeSceneById;
        private static Action<string>? _setAssetRootAndReloadAssets;
        private static Action<string, string, Double3>? _setSceneObjectLocalPosition;
        private static Action<string, string, Double3>? _setSceneObjectLocalRotation;
        private static Func<EditorRenderedFrame?>? _consumeLatestFrame;
        private static Func<int, int, RenderedMeshRaycastHit>? _raycastRenderedMeshAtPixel;
        private static Action<string, string, bool, float, float, float, float>? _setSceneObjectContour;
        private static Action<string>? _clearSceneContours;
        private static Action<bool>? _setAvatarPhysicsEnabled;
        private static Action<bool>? _setRuntimePaused;
        private static Func<bool>? _getRuntimePaused;
        private static Action<string, string, Double3>? _setSceneObjectLocalScale;
        private static Action? _stepRuntimeFrame;
        private static Action<string>? _setGameStartupFolder;
        private static Func<string>? _getGameStartupFolder;
        private static Action<Double3, int, int, bool>? _setGizmoState;
        private static Func<string, string, SceneTransform?>? _getSceneObjectLocalTransform;
        private static Func<string, string, Double3>? _getSceneObjectWorldPosition;
        private static Func<string, string, Double3, Double3>? _worldDeltaToLocalDelta;
        private static Func<Matrix4x4>? _getCameraView;
        private static Func<Matrix4x4>? _getCameraProjection;
        private static Action<int>? _setGizmoHover;
        private static Action<bool, int>? _setGizmoDrag;
        private static Func<string, LuaSyntaxError[]>? _checkLuaSyntax;
        private static Func<LuaApiMetadata[]>? _getLuaApiMetadata;
        private static Func<string, SceneData?>? _loadSceneFile;
        private static Func<string, AnimationClipData?>? _loadAnimationClip;
        private static Func<string, AnimatorControllerData?>? _loadAnimatorController;
        private static Action<string, AnimationClipData>? _registerAnimationClip;
        private static Action<string, AnimatorControllerData>? _registerAnimatorController;
        private static Func<double, double, double, double[]>? _eulerDegreesToQuaternion;
        private static Func<double, double, double, double, double[]>? _quaternionToEulerDegrees;
        private static Func<string, string, string[]>? _getAvatarMorphKeys;
        private static Func<string, string, string, float>? _getAvatarMorphWeight;
        private static Action<string, string, string, float>? _setAvatarMorphWeight;
        private static Func<string, PrefabData?>? _loadPrefabFile;
        private static Func<string, string?>? _validatePrefabFile;
        private static Func<SceneData, string, string, string, PrefabData?>? _extractPrefabData;
        private static Func<List<SceneObject>, List<SceneObject>>? _collectPrefabObjects;
        private static Func<PrefabData, SceneData, string?, string?, string?>? _instantiatePrefab;
        private static Action<AssetPreviewRequest>? _queueAssetPreview;
        private static Func<List<AssetPreviewResult>>? _consumeAssetPreviewResults;
        private static Action<AssetPreviewRequest>? _queueRenderViewerPreview;
        private static Func<string, int, AudioPreviewWaveform?>? _getAudioPreviewWaveform;
        private static Func<string, float, string>? _playAudioPreview;
        private static Action<string>? _stopAudioPreview;
        private static Func<string, float>? _getAudioPreviewPosition;
        private static Func<string, bool>? _isAudioPreviewPlaying;
        private static Action<string, float>? _setAudioPreviewVolume;
        private static Action<string, float>? _setAudioPreviewPosition;

        internal static void Bind(
            Func<EditorHostBootstrapInfo> bootstrapInfoProvider,
            Action<bool> setRenderWindowVisible,
            Action<int, int> setRenderWindowSize,
            Action requestRenderWindowClose,
            Func<bool> isRenderWindowAlive,
            Action runRenderFrame,
            Action<string> reloadSceneById,
            Action<string> removeSceneById,
            Action<string> setAssetRootAndReloadAssets,
            Action<string, string, Double3> setSceneObjectLocalPosition,
            Action<string, string, Double3> setSceneObjectLocalRotation,
            Action<string, string, Double3>? setSceneObjectLocalScale,
            Func<EditorRenderedFrame?> consumeLatestFrame,
            Func<int, int, RenderedMeshRaycastHit> raycastRenderedMeshAtPixel,
            Action<string, string, bool, float, float, float, float> setSceneObjectContour,
            Action<string> clearSceneContours,
            Action<bool> setAvatarPhysicsEnabled,
            Action<bool> setRuntimePaused,
            Func<bool> getRuntimePaused,
            Action stepRuntimeFrame,
            Action<string> setGameStartupFolder,
            Func<string> getGameStartupFolder,
            Action<Double3, int, int, bool> setGizmoState,
            Func<string, string, SceneTransform?> getSceneObjectLocalTransform,
            Func<string, string, Double3> getSceneObjectWorldPosition,
            Func<string, string, Double3, Double3> worldDeltaToLocalDelta,
            Func<Matrix4x4> getCameraView,
            Func<Matrix4x4> getCameraProjection,
            Action<int> setGizmoHover,
            Action<bool, int> setGizmoDrag,
            Func<string, LuaSyntaxError[]> checkLuaSyntax,
            Func<LuaApiMetadata[]> getLuaApiMetadata,
            Func<string, SceneData?> loadSceneFile,
            Func<string, AnimationClipData?> loadAnimationClip,
            Func<string, AnimatorControllerData?> loadAnimatorController,
            Action<string, AnimationClipData> registerAnimationClip,
            Action<string, AnimatorControllerData> registerAnimatorController,
            Func<double, double, double, double[]> eulerDegreesToQuaternion,
            Func<double, double, double, double, double[]> quaternionToEulerDegrees,
            Func<string, string, string[]> getAvatarMorphKeys,
            Func<string, string, string, float> getAvatarMorphWeight,
            Action<string, string, string, float> setAvatarMorphWeight,
            Func<string, PrefabData?> loadPrefabFile,
            Func<string, string?> validatePrefabFile,
            Func<SceneData, string, string, string, PrefabData?> extractPrefabData,
            Func<List<SceneObject>, List<SceneObject>> collectPrefabObjects,
            Func<PrefabData, SceneData, string?, string?, string?> instantiatePrefab,
            Action<AssetPreviewRequest> queueAssetPreview,
            Func<List<AssetPreviewResult>> consumeAssetPreviewResults,
            Action<AssetPreviewRequest> queueRenderViewerPreview,
            Func<string, int, AudioPreviewWaveform?> getAudioPreviewWaveform,
            Func<string, float, string> playAudioPreview,
            Action<string> stopAudioPreview,
            Func<string, float> getAudioPreviewPosition,
            Func<string, bool> isAudioPreviewPlaying,
            Action<string, float> setAudioPreviewVolume,
            Action<string, float> setAudioPreviewPosition)
        {
            _bootstrapInfoProvider = bootstrapInfoProvider;
            _setRenderWindowVisible = setRenderWindowVisible;
            _setRenderWindowSize = setRenderWindowSize;
            _requestRenderWindowClose = requestRenderWindowClose;
            _isRenderWindowAlive = isRenderWindowAlive;
            _runRenderFrame = runRenderFrame;
            _reloadSceneById = reloadSceneById;
            _removeSceneById = removeSceneById;
            _setAssetRootAndReloadAssets = setAssetRootAndReloadAssets;
            _setSceneObjectLocalPosition = setSceneObjectLocalPosition;
            _setSceneObjectLocalRotation = setSceneObjectLocalRotation;
            _setSceneObjectLocalScale = setSceneObjectLocalScale;
            _consumeLatestFrame = consumeLatestFrame;
            _raycastRenderedMeshAtPixel = raycastRenderedMeshAtPixel;
            _setSceneObjectContour = setSceneObjectContour;
            _clearSceneContours = clearSceneContours;
            _setAvatarPhysicsEnabled = setAvatarPhysicsEnabled;
            _setRuntimePaused = setRuntimePaused;
            _getRuntimePaused = getRuntimePaused;
            _stepRuntimeFrame = stepRuntimeFrame;
            _setGameStartupFolder = setGameStartupFolder;
            _getGameStartupFolder = getGameStartupFolder;
            _setGizmoState = setGizmoState;
            _getSceneObjectLocalTransform = getSceneObjectLocalTransform;
            _getSceneObjectWorldPosition = getSceneObjectWorldPosition;
            _worldDeltaToLocalDelta = worldDeltaToLocalDelta;
            _getCameraView = getCameraView;
            _getCameraProjection = getCameraProjection;
            _setGizmoHover = setGizmoHover;
            _setGizmoDrag = setGizmoDrag;
            _checkLuaSyntax = checkLuaSyntax;
            _getLuaApiMetadata = getLuaApiMetadata;
            _loadSceneFile = loadSceneFile;
            _loadAnimationClip = loadAnimationClip;
            _loadAnimatorController = loadAnimatorController;
            _registerAnimationClip = registerAnimationClip;
            _registerAnimatorController = registerAnimatorController;
            _eulerDegreesToQuaternion = eulerDegreesToQuaternion;
            _quaternionToEulerDegrees = quaternionToEulerDegrees;
            _getAvatarMorphKeys = getAvatarMorphKeys;
            _getAvatarMorphWeight = getAvatarMorphWeight;
            _setAvatarMorphWeight = setAvatarMorphWeight;
            _loadPrefabFile = loadPrefabFile;
            _validatePrefabFile = validatePrefabFile;
            _extractPrefabData = extractPrefabData;
            _collectPrefabObjects = collectPrefabObjects;
            _instantiatePrefab = instantiatePrefab;
            _queueAssetPreview = queueAssetPreview;
            _consumeAssetPreviewResults = consumeAssetPreviewResults;
            _queueRenderViewerPreview = queueRenderViewerPreview;
            _getAudioPreviewWaveform = getAudioPreviewWaveform;
            _playAudioPreview = playAudioPreview;
            _stopAudioPreview = stopAudioPreview;
            _getAudioPreviewPosition = getAudioPreviewPosition;
            _isAudioPreviewPlaying = isAudioPreviewPlaying;
            _setAudioPreviewVolume = setAudioPreviewVolume;
            _setAudioPreviewPosition = setAudioPreviewPosition;
        }

        internal static void Unbind()
        {
            _bootstrapInfoProvider = null;
            _setRenderWindowVisible = null;
            _setRenderWindowSize = null;
            _requestRenderWindowClose = null;
            _isRenderWindowAlive = null;
            _runRenderFrame = null;
            _reloadSceneById = null;
            _removeSceneById = null;
            _setAssetRootAndReloadAssets = null;
            _setSceneObjectLocalPosition = null;
            _setSceneObjectLocalRotation = null;
            _setSceneObjectLocalScale = null;
            _consumeLatestFrame = null;
            _raycastRenderedMeshAtPixel = null;
            _setSceneObjectContour = null;
            _clearSceneContours = null;
            _setAvatarPhysicsEnabled = null;
            _setRuntimePaused = null;
            _getRuntimePaused = null;
            _stepRuntimeFrame = null;
            _setGameStartupFolder = null;
            _getGameStartupFolder = null;
            _setGizmoState = null;
            _getSceneObjectLocalTransform = null;
            _getSceneObjectWorldPosition = null;
            _worldDeltaToLocalDelta = null;
            _getCameraView = null;
            _getCameraProjection = null;
            _setGizmoHover = null;
            _setGizmoDrag = null;
            _checkLuaSyntax = null;
            _getLuaApiMetadata = null;
            _loadSceneFile = null;
            _loadAnimationClip = null;
            _loadAnimatorController = null;
            _registerAnimationClip = null;
            _registerAnimatorController = null;
            _eulerDegreesToQuaternion = null;
            _quaternionToEulerDegrees = null;
            _getAvatarMorphKeys = null;
            _getAvatarMorphWeight = null;
            _setAvatarMorphWeight = null;
            _loadPrefabFile = null;
            _validatePrefabFile = null;
            _extractPrefabData = null;
            _collectPrefabObjects = null;
            _instantiatePrefab = null;
            _queueAssetPreview = null;
            _consumeAssetPreviewResults = null;
            _queueRenderViewerPreview = null;
            _getAudioPreviewWaveform = null;
            _playAudioPreview = null;
            _stopAudioPreview = null;
            _getAudioPreviewPosition = null;
            _isAudioPreviewPlaying = null;
            _setAudioPreviewVolume = null;
            _setAudioPreviewPosition = null;
        }

        public static void SetSceneObjectLocalPosition(string sceneId, string objectId, Double3 value)
        {
            if (string.IsNullOrWhiteSpace(sceneId))
                throw new ArgumentException("[X] Scene ID cannot be null or empty.", nameof(sceneId));

            if (string.IsNullOrWhiteSpace(objectId))
                throw new ArgumentException("[X] Object ID cannot be null or empty.", nameof(objectId));

            if (_setSceneObjectLocalPosition == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _setSceneObjectLocalPosition(sceneId, objectId, value);
        }

        public static void SetSceneObjectLocalRotation(string sceneId, string objectId, Double3 value)
        {
            if (string.IsNullOrWhiteSpace(sceneId))
                throw new ArgumentException("[X] Scene ID cannot be null or empty.", nameof(sceneId));

            if (string.IsNullOrWhiteSpace(objectId))
                throw new ArgumentException("[X] Object ID cannot be null or empty.", nameof(objectId));

            if (_setSceneObjectLocalRotation == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _setSceneObjectLocalRotation(sceneId, objectId, value);
        }

        public static void SetSceneObjectLocalScale(string sceneId, string objectId, Double3 value)
        {
            if (string.IsNullOrWhiteSpace(sceneId))
                throw new ArgumentException("[X] Scene ID cannot be null or empty.", nameof(sceneId));

            if (string.IsNullOrWhiteSpace(objectId))
                throw new ArgumentException("[X] Object ID cannot be null or empty.", nameof(objectId));

            if (_setSceneObjectLocalScale == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _setSceneObjectLocalScale(sceneId, objectId, value);
        }

        public static EditorRenderedFrame? ConsumeLatestFrame()
        {
            if (_consumeLatestFrame == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            return _consumeLatestFrame();
        }

        public static RenderedMeshRaycastHit RaycastRenderedMeshAtPixel(int screenX, int screenY)
        {
            if (_raycastRenderedMeshAtPixel == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            return _raycastRenderedMeshAtPixel(screenX, screenY);
        }

        public static void SetSceneObjectContour(
            string sceneId,
            string objectId,
            bool enabled,
            float r,
            float g,
            float b,
            float thicknessPixels)
        {
            if (string.IsNullOrWhiteSpace(sceneId))
                throw new ArgumentException("[X] Scene ID cannot be null or empty.", nameof(sceneId));

            if (string.IsNullOrWhiteSpace(objectId))
                throw new ArgumentException("[X] Object ID cannot be null or empty.", nameof(objectId));

            if (_setSceneObjectContour == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _setSceneObjectContour(sceneId, objectId, enabled, r, g, b, thicknessPixels);
        }

        public static void ClearSceneContours(string sceneId)
        {
            if (string.IsNullOrWhiteSpace(sceneId))
                throw new ArgumentException("[X] Scene ID cannot be null or empty.", nameof(sceneId));

            if (_clearSceneContours == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _clearSceneContours(sceneId);
        }

        public static void SetAssetRootAndReloadAssets(string assetRootPath)
        {
            if (string.IsNullOrWhiteSpace(assetRootPath))
                throw new ArgumentException("[X] Asset root path cannot be null or empty.", nameof(assetRootPath));

            if (_setAssetRootAndReloadAssets == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _setAssetRootAndReloadAssets(assetRootPath);
        }

        public static EditorHostBootstrapInfo GetBootstrapInfo()
        {
            if (_bootstrapInfoProvider == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            return _bootstrapInfoProvider();
        }

        public static void SetAvatarPhysicsEnabled(bool enabled)
        {
            if (_setAvatarPhysicsEnabled == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _setAvatarPhysicsEnabled(enabled);
        }

        public static void SetRuntimePaused(bool paused)
        {
            if (_setRuntimePaused == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _setRuntimePaused(paused);
        }

        public static bool GetRuntimePaused()
        {
            if (_getRuntimePaused == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            return _getRuntimePaused();
        }

        public static void StepRuntimeFrame()
        {
            if (_stepRuntimeFrame == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _stepRuntimeFrame();
        }

        public static void SetGameStartupFolder(string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath))
                throw new ArgumentException("[X] Folder path cannot be null or empty.", nameof(folderPath));

            if (_setGameStartupFolder == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _setGameStartupFolder(folderPath);
        }

        public static string GetGameStartupFolder()
        {
            if (_getGameStartupFolder == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            return _getGameStartupFolder();
        }

        public static bool IsRenderWindowAlive
        {
            get
            {
                if (_isRenderWindowAlive == null)
                    return false;

                return _isRenderWindowAlive();
            }
        }

        public static void SetRenderWindowVisible(bool visible)
        {
            if (_setRenderWindowVisible == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _setRenderWindowVisible(visible);
        }

        public static void SetRenderWindowSize(int width, int height)
        {
            if (width <= 0)
                throw new ArgumentOutOfRangeException(nameof(width));

            if (height <= 0)
                throw new ArgumentOutOfRangeException(nameof(height));

            if (_setRenderWindowSize == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _setRenderWindowSize(width, height);
        }

        public static void RequestRenderWindowClose()
        {
            if (_requestRenderWindowClose == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _requestRenderWindowClose();
        }

        public static void RunRenderFrame()
        {
            if (_runRenderFrame == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _runRenderFrame();
        }

        public static void ReloadSceneById(string sceneId)
        {
            if (string.IsNullOrWhiteSpace(sceneId))
                throw new ArgumentException("[X] Scene ID cannot be null or empty.", nameof(sceneId));

            if (_reloadSceneById == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _reloadSceneById(sceneId);
        }

        public static void RemoveSceneById(string sceneId)
        {
            if (string.IsNullOrWhiteSpace(sceneId))
                throw new ArgumentException("[X] Scene ID cannot be null or empty.", nameof(sceneId));

            if (_removeSceneById == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _removeSceneById(sceneId);
        }

        public static void SetGizmoState(Double3 worldPos, int mode, int hoveredAxis, bool visible)
        {
            if (_setGizmoState == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _setGizmoState(worldPos, mode, hoveredAxis, visible);
        }

        public static SceneTransform? GetSceneObjectLocalTransform(string sceneId, string objectId)
        {
            if (string.IsNullOrWhiteSpace(sceneId))
                throw new ArgumentException("[X] Scene ID cannot be null or empty.", nameof(sceneId));

            if (string.IsNullOrWhiteSpace(objectId))
                throw new ArgumentException("[X] Object ID cannot be null or empty.", nameof(objectId));

            if (_getSceneObjectLocalTransform == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            return _getSceneObjectLocalTransform(sceneId, objectId);
        }

        public static Double3 GetSceneObjectWorldPosition(string sceneId, string objectId)
        {
            if (string.IsNullOrWhiteSpace(sceneId))
                throw new ArgumentException("[X] Scene ID cannot be null or empty.", nameof(sceneId));

            if (string.IsNullOrWhiteSpace(objectId))
                throw new ArgumentException("[X] Object ID cannot be null or empty.", nameof(objectId));

            if (_getSceneObjectWorldPosition == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            return _getSceneObjectWorldPosition(sceneId, objectId);
        }

        public static Double3 WorldDeltaToLocalDelta(string sceneId, string objectId, Double3 worldDelta)
        {
            if (string.IsNullOrWhiteSpace(sceneId))
                throw new ArgumentException("[X] Scene ID cannot be null or empty.", nameof(sceneId));

            if (string.IsNullOrWhiteSpace(objectId))
                throw new ArgumentException("[X] Object ID cannot be null or empty.", nameof(objectId));

            if (_worldDeltaToLocalDelta == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            return _worldDeltaToLocalDelta(sceneId, objectId, worldDelta);
        }

        public static Matrix4x4 GetCameraView()
        {
            if (_getCameraView == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            return _getCameraView();
        }

        public static Matrix4x4 GetCameraProjection()
        {
            if (_getCameraProjection == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            return _getCameraProjection();
        }

        public static void SetGizmoHover(int hoveredAxis)
        {
            if (_setGizmoHover == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _setGizmoHover(hoveredAxis);
        }

        public static void SetGizmoDrag(bool dragging, int activeAxis)
        {
            if (_setGizmoDrag == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _setGizmoDrag(dragging, activeAxis);
        }

        public static LuaSyntaxError[] CheckLuaSyntax(string sourceCode)
        {
            if (_checkLuaSyntax == null)
                return Array.Empty<LuaSyntaxError>();

            return _checkLuaSyntax(sourceCode);
        }

        public static LuaApiMetadata[] GetLuaApiMetadata()
        {
            if (_getLuaApiMetadata == null)
                return Array.Empty<LuaApiMetadata>();

            return _getLuaApiMetadata();
        }

        public static SceneData? LoadSceneFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("[X] Scene file path cannot be null or empty.", nameof(filePath));

            if (_loadSceneFile == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            return _loadSceneFile(filePath);
        }

        public static PrefabData? LoadPrefabFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("[X] Prefab file path cannot be null or empty.", nameof(filePath));

            if (_loadPrefabFile == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            return _loadPrefabFile(filePath);
        }

        public static string? ValidatePrefabFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("[X] Prefab file path cannot be null or empty.", nameof(filePath));

            if (_validatePrefabFile == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            return _validatePrefabFile(filePath);
        }

        public static PrefabData? ExtractPrefabData(SceneData scene, string rootObjectId, string prefabId, string name)
        {
            if (scene == null)
                throw new ArgumentNullException(nameof(scene));

            if (string.IsNullOrWhiteSpace(rootObjectId))
                throw new ArgumentException("[X] Prefab root object ID cannot be null or empty.", nameof(rootObjectId));

            if (string.IsNullOrWhiteSpace(prefabId))
                throw new ArgumentException("[X] Prefab ID cannot be null or empty.", nameof(prefabId));

            if (_extractPrefabData == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            return _extractPrefabData(scene, rootObjectId, prefabId, name);
        }

        public static List<SceneObject> CollectPrefabObjects(List<SceneObject> sourceObjects)
        {
            if (sourceObjects == null)
                throw new ArgumentNullException(nameof(sourceObjects));

            if (_collectPrefabObjects == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            return _collectPrefabObjects(sourceObjects);
        }

        public static string? InstantiatePrefab(PrefabData prefab, SceneData targetScene, string? parentId, string? nameOverride)
        {
            if (prefab == null)
                throw new ArgumentNullException(nameof(prefab));

            if (targetScene == null)
                throw new ArgumentNullException(nameof(targetScene));

            if (_instantiatePrefab == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            return _instantiatePrefab(prefab, targetScene, parentId, nameOverride);
        }

        public static void QueueAssetPreview(AssetPreviewRequest request)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            if (string.IsNullOrWhiteSpace(request.RequestKey))
                throw new ArgumentException("[X] Asset preview request key cannot be null or empty.", nameof(request));

            if (_queueAssetPreview == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _queueAssetPreview(request);
        }

        public static List<AssetPreviewResult> ConsumeAssetPreviewResults()
        {
            if (_consumeAssetPreviewResults == null)
                return new List<AssetPreviewResult>();

            return _consumeAssetPreviewResults();
        }

        public static void QueueRenderViewerPreview(AssetPreviewRequest request)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            if (string.IsNullOrWhiteSpace(request.RequestKey))
                throw new ArgumentException("[X] Render viewer preview request key cannot be null or empty.", nameof(request));

            if (_queueRenderViewerPreview == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _queueRenderViewerPreview(request);
        }

        public static AudioPreviewWaveform? GetAudioPreviewWaveform(string filePath, int pointCount)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("[X] Audio file path cannot be null or empty.", nameof(filePath));

            if (_getAudioPreviewWaveform == null)
                return null;

            return _getAudioPreviewWaveform(filePath, pointCount);
        }

        public static string PlayAudioPreview(string filePath, float volume)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("[X] Audio file path cannot be null or empty.", nameof(filePath));

            if (_playAudioPreview == null)
                return string.Empty;

            return _playAudioPreview(filePath, volume);
        }

        public static void StopAudioPreview(string sourceId)
        {
            if (string.IsNullOrWhiteSpace(sourceId))
                return;

            if (_stopAudioPreview == null)
                return;

            _stopAudioPreview(sourceId);
        }

        public static float GetAudioPreviewPosition(string sourceId)
        {
            if (string.IsNullOrWhiteSpace(sourceId) || _getAudioPreviewPosition == null)
                return 0f;

            return _getAudioPreviewPosition(sourceId);
        }

        public static bool IsAudioPreviewPlaying(string sourceId)
        {
            if (string.IsNullOrWhiteSpace(sourceId) || _isAudioPreviewPlaying == null)
                return false;

            return _isAudioPreviewPlaying(sourceId);
        }

        public static void SetAudioPreviewVolume(string sourceId, float volume)
        {
            if (string.IsNullOrWhiteSpace(sourceId) || _setAudioPreviewVolume == null)
                return;

            _setAudioPreviewVolume(sourceId, volume);
        }

        public static void SetAudioPreviewPosition(string sourceId, float seconds)
        {
            if (string.IsNullOrWhiteSpace(sourceId) || _setAudioPreviewPosition == null)
                return;

            _setAudioPreviewPosition(sourceId, seconds);
        }

        public static AnimationClipData? LoadAnimationClip(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("[X] Animation clip file path cannot be null or empty.", nameof(filePath));

            if (_loadAnimationClip == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            return _loadAnimationClip(filePath);
        }

        public static AnimatorControllerData? LoadAnimatorController(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("[X] Animator controller file path cannot be null or empty.", nameof(filePath));

            if (_loadAnimatorController == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            return _loadAnimatorController(filePath);
        }

        public static void RegisterAnimationClip(string key, AnimationClipData data)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentException("[X] Animation clip key cannot be null or empty.", nameof(key));

            if (data == null)
                throw new ArgumentNullException(nameof(data));

            if (_registerAnimationClip == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _registerAnimationClip(key, data);
        }

        public static void RegisterAnimatorController(string key, AnimatorControllerData data)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentException("[X] Animator controller key cannot be null or empty.", nameof(key));

            if (data == null)
                throw new ArgumentNullException(nameof(data));

            if (_registerAnimatorController == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            _registerAnimatorController(key, data);
        }

        public static double[] EulerDegreesToQuaternion(double x, double y, double z)
        {
            if (_eulerDegreesToQuaternion == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            return _eulerDegreesToQuaternion(x, y, z);
        }

        public static double[] QuaternionToEulerDegrees(double x, double y, double z, double w)
        {
            if (_quaternionToEulerDegrees == null)
                throw new InvalidOperationException("[X] Editor host bridge is not bound.");

            return _quaternionToEulerDegrees(x, y, z, w);
        }

        public static string[] GetAvatarMorphKeys(string sceneId, string objectId)
        {
            if (string.IsNullOrWhiteSpace(sceneId))
                throw new ArgumentException("[X] Scene ID cannot be null or empty.", nameof(sceneId));

            if (string.IsNullOrWhiteSpace(objectId))
                throw new ArgumentException("[X] Object ID cannot be null or empty.", nameof(objectId));

            if (_getAvatarMorphKeys == null)
                return Array.Empty<string>();

            return _getAvatarMorphKeys(sceneId, objectId);
        }

        public static float GetAvatarMorphWeight(string sceneId, string objectId, string morphKey)
        {
            if (string.IsNullOrWhiteSpace(sceneId))
                throw new ArgumentException("[X] Scene ID cannot be null or empty.", nameof(sceneId));

            if (string.IsNullOrWhiteSpace(objectId))
                throw new ArgumentException("[X] Object ID cannot be null or empty.", nameof(objectId));

            if (string.IsNullOrWhiteSpace(morphKey))
                throw new ArgumentException("[X] Avatar morph key cannot be null or empty.", nameof(morphKey));

            if (_getAvatarMorphWeight == null)
                return 0f;

            return _getAvatarMorphWeight(sceneId, objectId, morphKey);
        }

        public static void SetAvatarMorphWeight(string sceneId, string objectId, string morphKey, float weight)
        {
            if (string.IsNullOrWhiteSpace(sceneId))
                throw new ArgumentException("[X] Scene ID cannot be null or empty.", nameof(sceneId));

            if (string.IsNullOrWhiteSpace(objectId))
                throw new ArgumentException("[X] Object ID cannot be null or empty.", nameof(objectId));

            if (string.IsNullOrWhiteSpace(morphKey))
                throw new ArgumentException("[X] Avatar morph key cannot be null or empty.", nameof(morphKey));

            if (_setAvatarMorphWeight == null)
                return;

            _setAvatarMorphWeight(sceneId, objectId, morphKey, weight);
        }

        public readonly struct LuaApiMetadata
        {
            public string Name { get; init; }
            public string Signature { get; init; }
            public string Description { get; init; }
            public string Category { get; init; }
        }

        public readonly struct LuaSyntaxError
        {
            public int Line { get; init; }
            public int Column { get; init; }
            public string Message { get; init; }
            public bool IsPrematureStreamTermination { get; init; }
        }

        public enum AssetPreviewKind
        {
            Material = 0,
            Prefab = 1,
            Avatar = 2,
            AnimationClip = 3
        }

        public sealed class AssetPreviewRequest
        {
            public string RequestKey { get; init; } = "";
            public AssetPreviewKind Kind { get; init; }
            public string MaterialKey { get; init; } = "";
            public string AssetFilePath { get; init; } = "";
            public string AvatarMeshKey { get; init; } = "";
            public int Width { get; init; } = 128;
            public int Height { get; init; } = 128;
            public string ViewerSessionKey { get; init; } = "";
            public int Sequence { get; init; }
            public double? ViewYawDegrees { get; init; }
            public double? ViewPitchDegrees { get; init; }
            public double? ViewZoom { get; init; }
            public double? AnimationTimeSeconds { get; init; }
        }

        public sealed class AssetPreviewResult
        {
            public string RequestKey { get; init; } = "";
            public EditorRenderedFrame? Frame { get; init; }
            public string ViewerSessionKey { get; init; } = "";
            public int Sequence { get; init; }
            public double AnimationDurationSeconds { get; init; }
            public double AnimationTimeSeconds { get; init; }
        }

        public sealed class AudioPreviewWaveform
        {
            public float[] Samples { get; init; } = Array.Empty<float>();
            public double DurationSeconds { get; init; }
            public int SampleRate { get; init; }
            public int Channels { get; init; }
        }
    }
}
