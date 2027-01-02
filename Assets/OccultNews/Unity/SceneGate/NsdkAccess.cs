using System;
using NianticSpatial.NSDK.AR.Auth;
using UnityEngine;

namespace OccultNews.SceneGate
{
    /// <summary>
    /// Hands NSDK an access token at runtime. Development builds get theirs from NSDK > Settings;
    /// a release build should fetch a short-lived token from its own backend and pass it here.
    /// </summary>
    public static class NsdkAccess
    {
        public static bool IsAuthorized
        {
            get
            {
                if (!NsdkSceneSource.IsAvailable) return false;
                try { return AuthClient.IsAuthorized(); }
                catch (InvalidOperationException) { return false; }
            }
        }

        /// <summary>Returns false when NSDK is not running or rejects the token.</summary>
        public static bool SetToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token) || !NsdkSceneSource.IsAvailable) return false;
            try
            {
                AuthClient.SetAccessToken(token);
                return true;
            }
            catch (InvalidOperationException e)
            {
                Debug.LogWarning("NSDK did not accept the access token: " + e.Message);
                return false;
            }
        }
    }
}
