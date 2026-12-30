using System;
using System.Collections.Generic;
using NianticSpatial.NSDK.AR.SceneSegmentation;
using NianticSpatial.NSDK.AR.Subsystems.SceneSegmentation;
using NianticSpatial.NSDK.AR.Utilities;
using NianticSpatial.NSDK.AR.XRSubsystems;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Management;
using Object = UnityEngine.Object;

namespace OccultNews.SceneGate
{
    /// <summary>Reads NSDK SceneSegmentation. Builds its own AR rig unless the scene already has one.</summary>
    public sealed class NsdkSceneSource : ISceneSource
    {
        const float ReadInterval = 0.15f;
        const uint InferenceRate = 10;

        GameObject rig;
        ARSceneSegmentationManager manager;
        bool ownsManager;
        Camera hidden;
        PackedChannels packed;
        uint? lastFrame;
        float nextRead;
        bool active;

        public static bool IsAvailable
        {
            get
            {
                var settings = XRGeneralSettings.Instance;
                var loader = settings != null && settings.Manager != null ? settings.Manager.activeLoader : null;
                return loader != null && loader.GetLoadedSubsystem<XRSceneSegmentationSubsystem>() != null;
            }
        }

        public SceneSourceStatus Status
        {
            get
            {
                if (!active || manager == null) return SceneSourceStatus.Unavailable;
                if (ARSession.state == ARSessionState.Unsupported) return SceneSourceStatus.Unavailable;
                var subsystem = manager.subsystem;
                if (subsystem == null) return SceneSourceStatus.Unavailable;
                return subsystem.running && manager.IsMetadataAvailable
                    ? SceneSourceStatus.Running
                    : SceneSourceStatus.Starting;
            }
        }

        public void Begin()
        {
            if (active) return;
            lastFrame = null;
            packed = null;
            nextRead = 0;
            if (!IsAvailable)
            {
                Debug.LogWarning("NSDK SceneSegmentation is not available. Check the NSDK loader in XR Plug-in Management.");
                return;
            }
            if (rig == null && Object.FindAnyObjectByType<ARSession>() == null) BuildRig();
            hidden = null;
            if (rig != null)
            {
                hidden = Camera.main;
                if (hidden != null) hidden.enabled = false;
                rig.SetActive(true);
            }
            if (manager == null)
            {
                manager = Object.FindAnyObjectByType<ARSceneSegmentationManager>(FindObjectsInactive.Include);
                if (manager == null)
                {
                    var go = new GameObject("Scene Segmentation");
                    if (rig != null) go.transform.SetParent(rig.transform, false);
                    manager = go.AddComponent<ARSceneSegmentationManager>();
                    manager.TargetFrameRate = InferenceRate;
                    ownsManager = true;
                }
            }
            manager.enabled = true;
            active = true;
        }

        public void End()
        {
            if (!active) return;
            active = false;
            if (ownsManager && manager != null) manager.enabled = false;
            if (rig != null) rig.SetActive(false);
            if (hidden != null) hidden.enabled = true;
            hidden = null;
        }

        public void Dispose()
        {
            End();
            if (rig != null) Object.Destroy(rig);
            else if (ownsManager && manager != null) Object.Destroy(manager.gameObject);
            rig = null;
            manager = null;
        }

        public bool TryRead(SceneFrame into)
        {
            if (!active || manager == null || Time.unscaledTime < nextRead) return false;
            nextRead = Time.unscaledTime + ReadInterval;
            var subsystem = manager.subsystem;
            if (subsystem == null || !subsystem.running || !manager.IsMetadataAvailable) return false;
            var id = subsystem.LatestFrameId;
            if (!id.HasValue || id == lastFrame) return false;

            if (!manager.TryAcquirePackedSceneSegmentationChannelsCpuImage(out var image, out var sampler)) return false;
            // NSDK 4.5 can report success with an empty image.
            if (!image.valid) return false;
            try
            {
                if (image.width <= 0 || image.height <= 0 || image.planeCount < 1) return false;
                var data = image.GetPlane(0).data;
                if (data.Length < image.width * image.height * 4) return false;
                var pixels = data.Reinterpret<uint>(1);
                int w = image.width, h = image.height;
                if (packed == null) packed = Map(manager.Channels);
                var map = packed;
                into.Fill((x, y) => map.Decode(pixels.Sample(w, h, new Vector2(x, y), sampler)));
            }
            catch (Exception e)
            {
                Debug.LogWarning("Could not read the segmentation result: " + e.Message);
                return false;
            }
            finally
            {
                image.Dispose();
            }
            lastFrame = id;
            return true;
        }

        static PackedChannels Map(IReadOnlyList<SceneSegmentationChannel> channels)
        {
            var order = new List<SceneChannel>();
            foreach (var c in channels)
            {
                SceneChannels.TryParse(ARSceneSegmentationManager.GetChannelNameFromEnum(c), out var mapped);
                order.Add(mapped);
            }
            return new PackedChannels(order);
        }

        void BuildRig()
        {
            rig = new GameObject("Scene Gate AR");
            rig.SetActive(false);

            var session = new GameObject("AR Session");
            session.transform.SetParent(rig.transform, false);
            session.AddComponent<ARSession>().matchFrameRateRequested = false;
            session.AddComponent<ARInputManager>();

            var originGo = new GameObject("XR Origin");
            originGo.transform.SetParent(rig.transform, false);
            var offset = new GameObject("Camera Offset");
            offset.transform.SetParent(originGo.transform, false);
            var cameraGo = new GameObject("AR Camera") { tag = "MainCamera" };
            cameraGo.transform.SetParent(offset.transform, false);

            var camera = cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 20f;
            cameraGo.AddComponent<ARCameraManager>();
            cameraGo.AddComponent<ARCameraBackground>();

            var pose = cameraGo.AddComponent<TrackedPoseDriver>();
            var position = new InputAction("Position", binding: "<XRHMD>/centerEyePosition", expectedControlType: "Vector3");
            position.AddBinding("<HandheldARInputDevice>/devicePosition");
            var rotation = new InputAction("Rotation", binding: "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion");
            rotation.AddBinding("<HandheldARInputDevice>/deviceRotation");
            pose.positionInput = new InputActionProperty(position);
            pose.rotationInput = new InputActionProperty(rotation);

            var origin = originGo.AddComponent<XROrigin>();
            origin.CameraFloorOffsetObject = offset;
            origin.Camera = camera;
        }
    }
}
