using System.Collections.Generic;
using UnityEngine;

namespace NurseShift
{
    /// <summary>
    /// Chunky arcade people, built entirely in code: big heads, readable faces, rounded bodies and
    /// procedural animation (walk, jog, talk, sit and type, lie in bed, blink, breathe, look at you).
    /// Everything is made of a few generated "blob" meshes, so no external art is needed.
    /// </summary>
    public static class CharacterFactory
    {
        public enum Outfit { Scrubs, Gown, Cleaner, Porter, Physio, Doctor }

        /// <summary>Ambient staff outfits: cloth is the top (tunic, polo or shirt); trousers, shoes and extras come from here.</summary>
        static Color TrouserColor(Outfit o, Color cloth)
        {
            switch (o)
            {
                case Outfit.Cleaner: return new Color(0.2f, 0.24f, 0.32f);
                case Outfit.Porter: return new Color(0.17f, 0.18f, 0.21f);
                case Outfit.Physio: return new Color(0.13f, 0.17f, 0.3f);
                case Outfit.Doctor: return new Color(0.24f, 0.26f, 0.32f);
                default: return Color.Lerp(cloth, Color.black, 0.22f);
            }
        }

        static Color ShoeColor(Outfit o)
        {
            switch (o)
            {
                case Outfit.Cleaner: return new Color(0.22f, 0.22f, 0.25f);
                case Outfit.Porter: return new Color(0.1f, 0.1f, 0.12f);
                case Outfit.Physio: return new Color(0.95f, 0.96f, 0.98f);
                case Outfit.Doctor: return new Color(0.32f, 0.2f, 0.14f);
                case Outfit.Gown: return new Color(0.98f, 0.78f, 0.22f);
                default: return new Color(0.93f, 0.94f, 0.96f);
            }
        }

        public static bool Available => true;

        // Play mode runs without a domain reload in this project, so statics are reset by hand.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            MeshGen.Clear();
            prims.Clear();
            CharacterAnimator.DebugIll = -1f;
            Interactable.All.Clear();
            Door.Movers.Clear();
        }

        /// <summary>Reference height of the figure before scaling (feet to top of the hair).</summary>
        public const float RefHeight = 1.65f;
        public const float HipY = 0.62f;
        public const float SeatHipY = 0.72f;   // perched on a high station stool

        /// <summary>Builds a character. The root sits at the feet and faces +Z. A CharacterAnimator is attached.</summary>
        public static GameObject Create(Transform parent, bool isFemale, Color skin, Outfit outfit, Color cloth, string hair, Color hairColor, float height)
        {
            var root = new GameObject("Character");
            root.layer = parent.gameObject.layer;
            root.transform.SetParent(parent, false);
            var r = new Rig { female = isFemale };
            int seedInt = Mathf.Abs((int)(skin.r * 997 + cloth.g * 641 + cloth.b * 211 + height * 313) + (isFemale ? 7 : 0) + (hair ?? "").Length * 31);
            var rnd = new System.Random(seedInt);
            bool scrubs = outfit == Outfit.Scrubs;
            bool clothed = outfit != Outfit.Gown;   // staff of any kind (patients wear a gown)
            bool coat = outfit == Outfit.Doctor;

            // ---------------- colours and materials
            Color skinShade = Color.Lerp(skin, new Color(0.45f, 0.25f, 0.2f), 0.2f);
            Color top = cloth;
            Color bottom = clothed ? TrouserColor(outfit, cloth) : cloth;
            Color shoe = ShoeColor(outfit);   // white clogs / yellow grip socks / work shoes
            Material mSkin = Mats.Get(skin, 0.38f);
            var mSkinShade = Mats.Get(skinShade, 0.3f);
            var mTop = Mats.Get(top, 0.12f);
            var mTopDark = Mats.Get(Color.Lerp(top, Color.black, 0.18f), 0.12f);
            var mBottom = Mats.Get(bottom, 0.12f);
            var mShoe = Mats.Get(shoe, 0.45f);
            var mSole = Mats.Get(new Color(0.55f, 0.58f, 0.62f), 0.3f);
            var mHair = Mats.Get(hairColor, 0.42f);
            var mWhite = Mats.Get(new Color(0.97f, 0.97f, 0.99f), 0.7f);
            var mPupil = Mats.Get(new Color(0.07f, 0.06f, 0.09f), 0.85f);
            var mBrow = Mats.Get(Color.Lerp(hairColor, Color.black, 0.35f), 0.2f);
            Material mMouth = Mats.Get(new Color(0.32f, 0.1f, 0.12f), 0.3f);
            Material mBlush = Mats.Get(Color.Lerp(skin, new Color(1f, 0.45f, 0.5f), 0.3f), 0.2f);
            if (!clothed)
            {
                // patients get their own skin, lip and cheek materials so illness can show on their face
                mSkin = new Material(mSkin);
                mMouth = new Material(mMouth);
                mBlush = new Material(mBlush);
                r.patient = true;
                r.skinMat = mSkin; r.mouthMat = mMouth; r.blushMat = mBlush;
                r.skin = skin; r.blush = mBlush.GetColor("_BaseColor"); r.lips = mMouth.GetColor("_BaseColor");
            }
            var mMetal = Mats.Get(new Color(0.75f, 0.78f, 0.82f), 0.85f);
            var mTube = Mats.Get(new Color(0.16f, 0.17f, 0.2f), 0.5f);

            // ---------------- skeleton
            var t = root.transform;
            r.hips = Pivot(t, "Hips", new Vector3(0, HipY, 0));
            r.spine = Pivot(r.hips, "Spine", new Vector3(0, 0.04f, 0));
            r.chest = Pivot(r.spine, "Chest", Vector3.zero);
            r.neck = Pivot(r.spine, "Neck", new Vector3(0, 0.46f, 0));
            r.head = Pivot(r.neck, "Head", new Vector3(0, 0.02f, 0));
            float shoulderX = isFemale ? 0.215f : 0.245f;
            r.armL = Pivot(r.spine, "ShoulderL", new Vector3(-shoulderX, 0.39f, 0));
            r.armR = Pivot(r.spine, "ShoulderR", new Vector3(shoulderX, 0.39f, 0));
            r.elbowL = Pivot(r.armL, "ElbowL", new Vector3(0, -0.22f, 0));
            r.elbowR = Pivot(r.armR, "ElbowR", new Vector3(0, -0.22f, 0));
            r.legL = Pivot(r.hips, "HipL", new Vector3(-0.105f, -0.03f, 0));
            r.legR = Pivot(r.hips, "HipR", new Vector3(0.105f, -0.03f, 0));
            r.kneeL = Pivot(r.legL, "KneeL", new Vector3(0, -0.27f, 0));
            r.kneeR = Pivot(r.legR, "KneeR", new Vector3(0, -0.27f, 0));
            r.footL = Pivot(r.kneeL, "FootL", new Vector3(0, -0.26f, 0));
            r.footR = Pivot(r.kneeR, "FootR", new Vector3(0, -0.26f, 0));

            // ---------------- torso
            float shoulderTaper = isFemale ? 0.92f : 1.08f;
            float hipTaper = isFemale ? 1.02f : 0.9f;
            Part(r.chest, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.55f, 0.55f, hipTaper, shoulderTaper), mTop,
                 new Vector3(0, 0.23f, 0), new Vector3(isFemale ? 0.43f : 0.47f, 0.5f, isFemale ? 0.29f : 0.31f));
            Part(r.hips, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.6f, 0.6f), clothed ? mBottom : mTop,
                 new Vector3(0, -0.02f, 0), new Vector3(isFemale ? 0.42f : 0.4f, 0.2f, 0.29f));

            if (scrubs)
            {
                // V-neck, breast pocket with pens, ID badge, stethoscope
                // V-neck: a skin diamond whose lower half shows below the neckline, edged with piping
                Part(r.chest, PrimitiveMesh(PrimitiveType.Cube), mSkin, new Vector3(0, 0.455f, 0.118f), new Vector3(0.12f, 0.12f, 0.03f), new Vector3(-22f, 0, 45f));
                Part(r.chest, PrimitiveMesh(PrimitiveType.Cube), mTopDark, new Vector3(-0.045f, 0.43f, 0.128f), new Vector3(0.016f, 0.13f, 0.02f), new Vector3(-22f, 0, 42f));
                Part(r.chest, PrimitiveMesh(PrimitiveType.Cube), mTopDark, new Vector3(0.045f, 0.43f, 0.128f), new Vector3(0.016f, 0.13f, 0.02f), new Vector3(-22f, 0, -42f));
                Part(r.chest, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.3f, 0.3f), mTopDark, new Vector3(-0.12f, 0.27f, 0.15f), new Vector3(0.12f, 0.11f, 0.02f));
                Part(r.chest, PrimitiveMesh(PrimitiveType.Cylinder), Mats.Get(new Color(0.2f, 0.35f, 0.85f), 0.5f), new Vector3(-0.095f, 0.335f, 0.155f), new Vector3(0.016f, 0.035f, 0.016f));
                Part(r.chest, PrimitiveMesh(PrimitiveType.Cylinder), Mats.Get(new Color(0.85f, 0.2f, 0.25f), 0.5f), new Vector3(-0.122f, 0.33f, 0.157f), new Vector3(0.016f, 0.03f, 0.016f));
                Part(r.chest, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.25f, 0.25f), mWhite, new Vector3(0.13f, 0.17f, 0.15f), new Vector3(0.085f, 0.11f, 0.015f));
                Part(r.chest, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.25f, 0.25f), Mats.Get(Palette.Accent, 0.4f), new Vector3(0.13f, 0.205f, 0.156f), new Vector3(0.087f, 0.025f, 0.012f));
                // stethoscope: a loop around the neck, two tubes down the chest, the bell on one side
                Part(r.chest, MeshGen.Arc(0.12f, 0.013f, 230f, 24, 8), mTube, new Vector3(0, 0.465f, 0.095f), Vector3.one, new Vector3(-78f, 0, 0)).name = "Stethoscope";
                Part(r.chest, PrimitiveMesh(PrimitiveType.Capsule), mTube, new Vector3(-0.085f, 0.36f, 0.148f), new Vector3(0.026f, 0.075f, 0.026f), new Vector3(-12f, 0, -8f));
                Part(r.chest, PrimitiveMesh(PrimitiveType.Capsule), mTube, new Vector3(0.085f, 0.36f, 0.148f), new Vector3(0.026f, 0.075f, 0.026f), new Vector3(-12f, 0, 8f));
                Part(r.chest, Round(), mMetal, new Vector3(0.098f, 0.285f, 0.16f), new Vector3(0.055f, 0.055f, 0.03f));
            }
            else if (clothed)
            {
                BuildStaffTop(r, outfit, top, mSkin, mTop, mTopDark, mWhite, mTube, mMetal);
            }
            else
            {
                // gown: round neckline and a soft dotted print
                Part(r.chest, Round(), mSkin, new Vector3(0, 0.44f, 0.06f), new Vector3(0.18f, 0.1f, 0.12f));
                var dot = Mats.Get(Color.Lerp(top, Color.white, 0.5f), 0.15f);
                for (int i = 0; i < 7; i++)
                {
                    float x = -0.15f + (i % 4) * 0.1f + (i >= 4 ? 0.05f : 0);
                    float y = i >= 4 ? 0.14f : 0.3f;
                    Part(r.chest, Round(), dot, new Vector3(x, y, 0.152f), new Vector3(0.035f, 0.035f, 0.012f));
                }
            }

            // ---------------- arms: sleeve, upper arm, forearm, mitten hand with thumb
            foreach (int side in new[] { -1, 1 })
            {
                var arm = side < 0 ? r.armL : r.armR;
                var elbow = side < 0 ? r.elbowL : r.elbowR;
                Part(arm, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.85f, 0.85f), coat ? mWhite : mTop, new Vector3(0, -0.04f, 0), new Vector3(0.16f, 0.17f, 0.16f));
                Part(arm, PrimitiveMesh(PrimitiveType.Capsule), coat ? mWhite : clothed ? mSkin : mTop, new Vector3(0, -0.12f, 0), new Vector3(0.105f, 0.1f, 0.105f));
                Part(elbow, Round(), mSkin, Vector3.zero, new Vector3(0.1f, 0.1f, 0.1f));
                Part(elbow, PrimitiveMesh(PrimitiveType.Capsule), mSkin, new Vector3(0, -0.085f, 0), new Vector3(0.095f, 0.095f, 0.095f));
                var hand = Pivot(elbow, "Hand", new Vector3(0, -0.2f, 0));
                Part(hand, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.7f, 0.75f), mSkin, new Vector3(0, -0.015f, 0.005f), new Vector3(0.1f, 0.12f, 0.075f));
                Part(hand, Round(), mSkin, new Vector3(-side * 0.012f, 0.012f, 0.035f), new Vector3(0.035f, 0.05f, 0.035f), new Vector3(-20f, 0, 0));
                if (!clothed && side > 0)   // hospital wristband
                    Part(elbow, PrimitiveMesh(PrimitiveType.Cylinder), mWhite, new Vector3(0, -0.165f, 0), new Vector3(0.1f, 0.012f, 0.1f));
                if (clothed && side < 0)    // watch
                    Part(elbow, PrimitiveMesh(PrimitiveType.Cylinder), mTube, new Vector3(0, -0.16f, 0), new Vector3(0.102f, 0.014f, 0.102f));
                if (side < 0) r.handL = hand; else r.handR = hand;
            }

            // ---------------- legs: thigh, shin, rounded shoe
            foreach (int side in new[] { -1, 1 })
            {
                var leg = side < 0 ? r.legL : r.legR;
                var knee = side < 0 ? r.kneeL : r.kneeR;
                var foot = side < 0 ? r.footL : r.footR;
                Part(leg, PrimitiveMesh(PrimitiveType.Capsule), clothed ? mBottom : mTop, new Vector3(0, -0.13f, 0), new Vector3(0.175f, 0.155f, 0.175f));
                Part(knee, Round(), clothed ? mBottom : mSkin, Vector3.zero, clothed ? new Vector3(0.158f, 0.158f, 0.158f) : new Vector3(0.12f, 0.12f, 0.12f));
                Part(knee, PrimitiveMesh(PrimitiveType.Capsule), clothed ? mBottom : mSkin, new Vector3(0, -0.12f, 0), new Vector3(clothed ? 0.155f : 0.115f, 0.14f, clothed ? 0.155f : 0.115f));
                if (!clothed)
                    Part(knee, PrimitiveMesh(PrimitiveType.Capsule), mShoe, new Vector3(0, -0.21f, 0), new Vector3(0.12f, 0.06f, 0.12f));
                Part(foot, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.55f, 0.7f), mShoe, new Vector3(0, -0.03f, 0.05f), new Vector3(0.15f, 0.09f, 0.25f));
                if (clothed)
                    Part(foot, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.55f, 0.7f), mSole, new Vector3(0, -0.058f, 0.05f), new Vector3(0.155f, 0.025f, 0.255f));
            }

            // ---------------- head and face
            var h = r.head;
            Part(h, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.82f, 0.8f), mSkin, new Vector3(0, 0.22f, 0), new Vector3(0.48f, 0.47f, 0.44f));
            Part(h, PrimitiveMesh(PrimitiveType.Cylinder), mSkin, new Vector3(0, -0.005f, -0.02f), new Vector3(0.12f, 0.04f, 0.12f));   // neck
            Part(h, Round(), mSkin, new Vector3(-0.24f, 0.2f, -0.01f), new Vector3(0.06f, 0.11f, 0.08f));   // ears
            Part(h, Round(), mSkin, new Vector3(0.24f, 0.2f, -0.01f), new Vector3(0.06f, 0.11f, 0.08f));
            foreach (int side in new[] { -1, 1 })
            {
                // eye: white, big pupil, sparkle; the whole eye squashes to blink
                var eye = Pivot(h, side < 0 ? "EyeL" : "EyeR", new Vector3(side * 0.095f, 0.235f, 0.212f));
                Part(eye, Round(), mWhite, Vector3.zero, new Vector3(0.095f, 0.11f, 0.05f));
                var pupil = Pivot(eye, "Pupil", new Vector3(0, -0.005f, 0.02f));
                Part(pupil, Round(), mPupil, Vector3.zero, new Vector3(0.06f, 0.075f, 0.025f));
                Part(pupil, Round(), mWhite, new Vector3(0.012f, 0.018f, 0.012f), new Vector3(0.02f, 0.022f, 0.01f));
                var brow = Pivot(h, side < 0 ? "BrowL" : "BrowR", new Vector3(side * 0.105f, 0.318f, 0.212f));
                Part(brow, PrimitiveMesh(PrimitiveType.Capsule), mBrow, Vector3.zero, new Vector3(0.02f, 0.032f, 0.018f), new Vector3(0, 0, 90));
                if (side < 0) { r.eyeL = eye; r.pupilL = pupil; r.browL = brow; } else { r.eyeR = eye; r.pupilR = pupil; r.browR = brow; }
                Part(h, Round(), mBlush, new Vector3(side * 0.15f, 0.16f, 0.192f), new Vector3(0.075f, 0.04f, 0.02f), new Vector3(0, side * 28f, 0));
            }
            Part(h, Round(), mSkinShade, new Vector3(0, 0.185f, 0.225f), new Vector3(0.055f, 0.05f, 0.05f));   // nose
            r.mouth = Pivot(h, "Mouth", new Vector3(0, 0.112f, 0.208f));
            Part(r.mouth, MeshGen.Arc(0.045f, 0.011f, 120f, 14, 6), mMouth, Vector3.zero, Vector3.one);
            r.mouthOpen = Part(r.mouth, Round(), mMouth, new Vector3(0, 0.012f, 0), new Vector3(0.065f, 0.045f, 0.02f)).transform;
            r.mouthOpen.gameObject.SetActive(false);

            if (r.patient)
            {
                // tired, sunken eyes and beads of sweat, shown when the patient is unwell
                var circles = Mats.Get(Color.Lerp(skin, new Color(0.35f, 0.25f, 0.4f), 0.4f), 0.2f);
                r.sickBits = new List<GameObject>
                {
                    Part(h, Round(), circles, new Vector3(-0.095f, 0.175f, 0.197f), new Vector3(0.085f, 0.03f, 0.02f)),
                    Part(h, Round(), circles, new Vector3(0.095f, 0.175f, 0.197f), new Vector3(0.085f, 0.03f, 0.02f)),
                };
                var sweat = Mats.Get(new Color(0.8f, 0.9f, 1f), 0.95f);
                r.sweatBits = new List<GameObject>
                {
                    Part(h, Round(), sweat, new Vector3(-0.07f, 0.37f, 0.19f), new Vector3(0.018f, 0.026f, 0.014f)),
                    Part(h, Round(), sweat, new Vector3(0.11f, 0.355f, 0.19f), new Vector3(0.016f, 0.022f, 0.012f)),
                    Part(h, Round(), sweat, new Vector3(0.02f, 0.39f, 0.18f), new Vector3(0.014f, 0.02f, 0.012f)),
                    Part(h, Round(), sweat, new Vector3(-0.19f, 0.28f, 0.12f), new Vector3(0.016f, 0.024f, 0.012f)),
                };
                foreach (var g in r.sickBits) g.SetActive(false);
                foreach (var g in r.sweatBits) g.SetActive(false);
            }

            BuildHair(h, hair, mHair, rnd);

            // ---------------- finish
            float k = height / RefHeight;
            r.scale = k;
            root.transform.localScale = Vector3.one * k;
            foreach (var tr in root.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = root.layer;
            var anim = root.AddComponent<CharacterAnimator>();
            anim.Init(r, (float)rnd.NextDouble() * 100f);
            return root;
        }

        /// <summary>Tops for the ambient staff outfits (cleaner tunic and apron, porter and physio polos, doctor's white coat).</summary>
        static void BuildStaffTop(Rig r, Outfit outfit, Color top, Material mSkin, Material mTop, Material mTopDark, Material mWhite, Material mTube, Material mMetal)
        {
            var cube = PrimitiveMesh(PrimitiveType.Cube);
            var caps = PrimitiveMesh(PrimitiveType.Capsule);
            Material lanyard = Mats.Get(new Color(0.16f, 0.45f, 0.82f), 0.3f);
            bool polo = outfit == Outfit.Porter || outfit == Outfit.Physio;
            if (outfit == Outfit.Cleaner)
            {
                // tunic with a round neck, a glossy plastic apron with neck strap and ties
                Part(r.chest, Round(), mSkin, new Vector3(0, 0.44f, 0.06f), new Vector3(0.18f, 0.1f, 0.12f));
                Part(r.chest, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.6f, 0.6f), mTopDark, new Vector3(0, 0.445f, 0.05f), new Vector3(0.2f, 0.05f, 0.14f));
                var apron = Mats.Get(Color.Lerp(top, Color.white, 0.62f), 0.75f);
                Part(r.chest, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.4f, 0.4f), apron, new Vector3(0, 0.15f, 0.128f), new Vector3(0.34f, 0.4f, 0.05f));
                Part(r.hips, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.4f, 0.4f), apron, new Vector3(0, -0.1f, 0.135f), new Vector3(0.36f, 0.3f, 0.04f));
                Part(r.chest, caps, apron, new Vector3(-0.075f, 0.39f, 0.1f), new Vector3(0.018f, 0.07f, 0.018f), new Vector3(-30f, 0, 25f));
                Part(r.chest, caps, apron, new Vector3(0.075f, 0.39f, 0.1f), new Vector3(0.018f, 0.07f, 0.018f), new Vector3(-30f, 0, -25f));
                Part(r.chest, cube, apron, new Vector3(0, 0.02f, 0), new Vector3(0.47f, 0.025f, 0.33f));   // waist tie
                // name badge
                Part(r.chest, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.25f, 0.25f), mWhite, new Vector3(-0.11f, 0.3f, 0.152f), new Vector3(0.08f, 0.04f, 0.012f));
                return;
            }
            if (polo)
            {
                // polo: skin at the neck, a folded collar, a button placket and an embroidered badge
                Color collarC = outfit == Outfit.Physio ? new Color(0.96f, 0.97f, 0.99f) : Color.Lerp(top, Color.black, 0.25f);
                var collar = Mats.Get(collarC, 0.2f);
                Part(r.chest, Round(), mSkin, new Vector3(0, 0.45f, 0.07f), new Vector3(0.15f, 0.08f, 0.11f));
                Part(r.chest, cube, collar, new Vector3(-0.055f, 0.455f, 0.1f), new Vector3(0.1f, 0.02f, 0.07f), new Vector3(-25f, -30f, -18f));
                Part(r.chest, cube, collar, new Vector3(0.055f, 0.455f, 0.1f), new Vector3(0.1f, 0.02f, 0.07f), new Vector3(-25f, 30f, 18f));
                Part(r.chest, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.6f, 0.6f), collar, new Vector3(0, 0.47f, 0.0f), new Vector3(0.2f, 0.04f, 0.16f));
                Part(r.chest, cube, mTopDark, new Vector3(0, 0.38f, 0.135f), new Vector3(0.035f, 0.11f, 0.01f), new Vector3(-18f, 0, 0));
                Part(r.chest, Round(), mWhite, new Vector3(0, 0.4f, 0.142f), new Vector3(0.012f, 0.012f, 0.008f));
                Part(r.chest, Round(), mWhite, new Vector3(0, 0.36f, 0.148f), new Vector3(0.012f, 0.012f, 0.008f));
                Part(r.chest, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.3f, 0.3f), collar, new Vector3(-0.12f, 0.3f, 0.152f), new Vector3(0.07f, 0.05f, 0.01f));
                // sleeve cuffs in the collar colour
                foreach (var arm in new[] { r.armL, r.armR })
                    Part(arm, PrimitiveMesh(PrimitiveType.Cylinder), collar, new Vector3(0, -0.105f, 0), new Vector3(0.15f, 0.012f, 0.15f));
            }
            if (outfit == Outfit.Doctor)
            {
                // shirt and tie under an open white coat that hangs to mid-thigh
                Part(r.chest, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.55f, 0.55f, r.female ? 1.02f : 0.9f, r.female ? 0.92f : 1.08f), mWhite,
                     new Vector3(0, 0.225f, -0.004f), new Vector3(r.female ? 0.455f : 0.495f, 0.515f, r.female ? 0.305f : 0.325f));
                Part(r.chest, cube, mTop, new Vector3(0, 0.37f, 0.156f), new Vector3(0.1f, 0.2f, 0.012f), new Vector3(-14f, 0, 0));
                Part(r.chest, cube, Mats.Get(Color.Lerp(top, new Color(0.15f, 0.2f, 0.4f), 0.7f), 0.35f), new Vector3(0, 0.36f, 0.164f), new Vector3(0.032f, 0.15f, 0.008f), new Vector3(-14f, 0, 0));
                Part(r.chest, cube, mWhite, new Vector3(-0.06f, 0.38f, 0.164f), new Vector3(0.03f, 0.2f, 0.014f), new Vector3(-14f, 0, 14f));
                Part(r.chest, cube, mWhite, new Vector3(0.06f, 0.38f, 0.164f), new Vector3(0.03f, 0.2f, 0.014f), new Vector3(-14f, 0, -14f));
                Part(r.chest, Round(), mSkin, new Vector3(0, 0.46f, 0.07f), new Vector3(0.13f, 0.07f, 0.1f));
                Part(r.hips, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.6f, 0.6f, 1.12f, 1f), mWhite, new Vector3(0, -0.12f, -0.01f), new Vector3(0.47f, 0.36f, 0.33f));
                Part(r.hips, cube, Mats.Get(new Color(0.85f, 0.87f, 0.9f), 0.5f), new Vector3(-0.13f, -0.1f, 0.155f), new Vector3(0.11f, 0.09f, 0.012f));
                Part(r.hips, cube, Mats.Get(new Color(0.85f, 0.87f, 0.9f), 0.5f), new Vector3(0.13f, -0.1f, 0.155f), new Vector3(0.11f, 0.09f, 0.012f));
                // stethoscope draped around the neck and pens in the breast pocket
                Part(r.chest, MeshGen.Arc(0.12f, 0.013f, 230f, 24, 8), mTube, new Vector3(0, 0.47f, 0.095f), Vector3.one, new Vector3(-78f, 0, 0)).name = "Stethoscope";
                Part(r.chest, caps, mTube, new Vector3(-0.1f, 0.36f, 0.16f), new Vector3(0.026f, 0.075f, 0.026f), new Vector3(-12f, 0, -8f));
                Part(r.chest, caps, mTube, new Vector3(0.1f, 0.36f, 0.16f), new Vector3(0.026f, 0.075f, 0.026f), new Vector3(-12f, 0, 8f));
                Part(r.chest, Round(), mMetal, new Vector3(0.11f, 0.285f, 0.168f), new Vector3(0.055f, 0.055f, 0.03f));
                Part(r.chest, PrimitiveMesh(PrimitiveType.Cylinder), Mats.Get(new Color(0.2f, 0.35f, 0.85f), 0.5f), new Vector3(-0.15f, 0.3f, 0.16f), new Vector3(0.016f, 0.035f, 0.016f));
            }
            // lanyard and ID card (porter, physio, doctor)
            Part(r.chest, caps, lanyard, new Vector3(-0.05f, 0.34f, 0.14f), new Vector3(0.016f, 0.09f, 0.012f), new Vector3(-16f, 0, -14f));
            Part(r.chest, caps, lanyard, new Vector3(0.05f, 0.34f, 0.14f), new Vector3(0.016f, 0.09f, 0.012f), new Vector3(-16f, 0, 14f));
            Part(r.chest, cube, mWhite, new Vector3(0, 0.22f, 0.162f), new Vector3(0.07f, 0.095f, 0.008f));
            Part(r.chest, cube, lanyard, new Vector3(0, 0.255f, 0.167f), new Vector3(0.07f, 0.02f, 0.004f));
        }

        static void BuildHair(Transform h, string hair, Material m, System.Random rnd)
        {
            hair = hair ?? "";
            bool buzzed = hair.Contains("Buzzed");
            bool bun = hair.Contains("Buns");
            bool longHair = hair.Contains("Long");
            bool parted = hair.Contains("Parted");

            // the cap: an open shell over the top and back of the head, tilted so the forehead shows
            float puff = buzzed ? 1.06f : 1.09f;
            Part(h, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.8f, 0.8f, 1f, 1f, 0.45f), m,
                 new Vector3(0, buzzed ? 0.232f : 0.238f, buzzed ? -0.006f : -0.016f),
                 new Vector3(0.48f * puff, 0.47f * puff, 0.44f * puff), new Vector3(buzzed ? -36f : -40f, 0, 0)).name = "HairCap";
            if (buzzed) return;

            // a soft fringe of locks across the forehead
            int locks = parted ? 4 : 3;
            for (int i = 0; i < locks; i++)
            {
                float u = i / (float)(locks - 1);
                float x = Mathf.Lerp(-0.15f, 0.12f, u) + (parted ? 0.02f : 0f);
                float y = 0.4f - Mathf.Abs(x) * 0.25f + (float)rnd.NextDouble() * 0.01f;
                Part(h, Round(), m, new Vector3(x, y, 0.16f), new Vector3(0.15f, 0.085f, 0.1f),
                     new Vector3(-20f, 0, parted ? -18f - u * 10f : (u - 0.5f) * 30f));
            }
            // temples
            Part(h, Round(), m, new Vector3(-0.218f, 0.29f, 0.03f), new Vector3(0.07f, 0.16f, 0.17f));
            Part(h, Round(), m, new Vector3(0.218f, 0.29f, 0.03f), new Vector3(0.07f, 0.16f, 0.17f));

            if (bun)
            {
                Part(h, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.85f, 0.85f), m, new Vector3(0, 0.46f, -0.13f), new Vector3(0.2f, 0.18f, 0.18f));
                Part(h, PrimitiveMesh(PrimitiveType.Cylinder), Mats.Get(Palette.Accent, 0.4f), new Vector3(0, 0.41f, -0.11f), new Vector3(0.13f, 0.012f, 0.13f), new Vector3(-50f, 0, 0));
            }
            if (longHair)
            {
                Part(h, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.7f, 0.7f, 0.92f, 1f), m, new Vector3(0, 0.12f, -0.13f), new Vector3(0.46f, 0.36f, 0.2f));
                Part(h, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.75f, 0.75f), m, new Vector3(-0.205f, 0.1f, -0.02f), new Vector3(0.09f, 0.26f, 0.16f));
                Part(h, MeshGen.Blob(0.5f, 0.5f, 0.5f, 0.75f, 0.75f), m, new Vector3(0.205f, 0.1f, -0.02f), new Vector3(0.09f, 0.26f, 0.16f));
            }
            if (parted)
                Part(h, Round(), m, new Vector3(0.06f, 0.455f, 0.05f), new Vector3(0.24f, 0.08f, 0.24f), new Vector3(-10f, 0, -8f));
        }

        // ------------------------------------------------------------------ helpers

        static Mesh Round() => MeshGen.Blob(0.5f, 0.5f, 0.5f, 1f, 1f);

        static Transform Pivot(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            return go.transform;
        }

        static GameObject Part(Transform parent, Mesh mesh, Material m, Vector3 pos, Vector3 scale, Vector3 euler = default)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        static readonly Dictionary<PrimitiveType, Mesh> prims = new Dictionary<PrimitiveType, Mesh>();
        static Mesh PrimitiveMesh(PrimitiveType type)
        {
            if (prims.TryGetValue(type, out var m) && m) return m;
            var go = GameObject.CreatePrimitive(type);
            m = go.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(go);
            prims[type] = m;
            return m;
        }

        public class Rig
        {
            public bool female;
            public float scale = 1f;
            public Transform hips, spine, chest, neck, head, armL, armR, elbowL, elbowR, handL, handR, legL, legR, kneeL, kneeR, footL, footR;
            public Transform eyeL, eyeR, pupilL, pupilR, browL, browR, mouth, mouthOpen;
            public bool patient;
            public Material skinMat, mouthMat, blushMat;
            public Color skin, blush, lips;
            public List<GameObject> sickBits, sweatBits;
        }
    }

    /// <summary>Generated meshes: rounded "blobs" (superellipsoids with optional taper and an open bottom) and tube arcs.</summary>
    public static class MeshGen
    {
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
        public static void Clear() => cache.Clear();

        static float SPow(float v, float e) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), e);

        /// <summary>
        /// Superellipsoid with radii (a,b,c); e1 shapes the vertical profile, e2 the horizontal one (1 = round, smaller = boxier).
        /// taperBottom/taperTop scale the width at the bottom and top; openBelow (0..1 of the height) leaves the bottom open.
        /// </summary>
        public static Mesh Blob(float a, float b, float c, float e1, float e2, float taperBottom = 1f, float taperTop = 1f, float openBelow = 0f)
        {
            string key = $"blob{a}_{b}_{c}_{e1}_{e2}_{taperBottom}_{taperTop}_{openBelow}";
            if (cache.TryGetValue(key, out var mesh) && mesh) return mesh;
            int nu = 28, nv = 18;
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float vMin = -Mathf.PI / 2f;
            if (openBelow > 0f) vMin = Mathf.Asin(Mathf.Clamp(openBelow * 2f - 1f, -1f, 1f));
            for (int j = 0; j <= nv; j++)
            {
                float v = Mathf.Lerp(vMin, Mathf.PI / 2f, j / (float)nv);
                float cv = Mathf.Cos(v), sv = Mathf.Sin(v);
                for (int i = 0; i <= nu; i++)
                {
                    float u = -Mathf.PI + 2f * Mathf.PI * i / nu;
                    float cu = Mathf.Cos(u), su = Mathf.Sin(u);
                    float y = b * SPow(sv, e1);
                    float taper = Mathf.Lerp(taperBottom, taperTop, (y / b + 1f) * 0.5f);
                    float x = a * taper * SPow(cv, e1) * SPow(su, e2);
                    float z = c * taper * SPow(cv, e1) * SPow(cu, e2);
                    var n = new Vector3(SPow(cv, 2f - e1) * SPow(su, 2f - e2) / (a * taper), SPow(sv, 2f - e1) / b, SPow(cv, 2f - e1) * SPow(cu, 2f - e2) / (c * taper));
                    if (n.sqrMagnitude < 1e-8f) n = new Vector3(0, Mathf.Sign(sv), 0);
                    verts.Add(new Vector3(x, y, z));
                    norms.Add(n.normalized);
                    uvs.Add(new Vector2(i / (float)nu, j / (float)nv));
                }
            }
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    int a0 = j * (nu + 1) + i, a1 = a0 + 1, b0 = a0 + nu + 1, b1 = b0 + 1;
                    tris.Add(a0); tris.Add(a1); tris.Add(b0);
                    tris.Add(a1); tris.Add(b1); tris.Add(b0);
                }
            for (int j = 0; j <= nv; j++)   // weld the seam normals so there is no crease
            {
                int s0 = j * (nu + 1), s1 = s0 + nu;
                var avg = (norms[s0] + norms[s1]).normalized;
                norms[s0] = avg; norms[s1] = avg;
            }
            mesh = new Mesh { name = "Blob" };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            cache[key] = mesh;
            return mesh;
        }

        /// <summary>A tube bent into a U-shaped arc in the XY plane: radius R, tube radius r, opening angle in degrees, lowest point at the origin.</summary>
        public static Mesh Arc(float R, float r, float degrees, int segs, int sides)
        {
            string key = $"arc{R}_{r}_{degrees}_{segs}_{sides}";
            if (cache.TryGetValue(key, out var mesh) && mesh) return mesh;
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            float half = degrees * Mathf.Deg2Rad * 0.5f;
            for (int i = 0; i <= segs; i++)
            {
                float a = -Mathf.PI / 2f - half + 2f * half * i / segs;
                var center = new Vector3(Mathf.Cos(a) * R, Mathf.Sin(a) * R + R, 0);
                var radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                for (int s = 0; s <= sides; s++)
                {
                    float b = 2f * Mathf.PI * s / sides;
                    var n = radial * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                    verts.Add(center + n * r);
                    norms.Add(n);
                }
            }
            for (int i = 0; i < segs; i++)
                for (int s = 0; s < sides; s++)
                {
                    int a0 = i * (sides + 1) + s, a1 = a0 + 1, b0 = a0 + sides + 1, b1 = b0 + 1;
                    tris.Add(a0); tris.Add(b0); tris.Add(a1);
                    tris.Add(a1); tris.Add(b0); tris.Add(b1);
                }
            foreach (int ring in new[] { 0, segs })   // rounded end caps
            {
                int c = verts.Count;
                var p = Vector3.zero;
                for (int s = 0; s < sides; s++) p += verts[ring * (sides + 1) + s];
                p /= sides;
                float a = -Mathf.PI / 2f - half + 2f * half * ring / segs;
                var tangent = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0) * (ring == 0 ? -1f : 1f);
                verts.Add(p + tangent * r * 0.6f); norms.Add(tangent);
                for (int s = 0; s < sides; s++)
                {
                    int v0 = ring * (sides + 1) + s, v1 = v0 + 1;
                    if (ring == 0) { tris.Add(c); tris.Add(v0); tris.Add(v1); }
                    else { tris.Add(c); tris.Add(v1); tris.Add(v0); }
                }
            }
            mesh = new Mesh { name = "Arc" };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            cache[key] = mesh;
            return mesh;
        }
    }

    /// <summary>
    /// Procedural animation for the arcade people. Play takes the classic clip names
    /// (Idle_Loop, Walk_Loop, Jog_Fwd_Loop, Idle_Talking_Loop, Sitting_Idle_Loop, Sitting_Talking_Loop).
    /// </summary>
    public class CharacterAnimator : MonoBehaviour
    {
        public float speed = 1f;
        public Transform chest;
        /// <summary>0 = content, 1 = distressed (brows, mouth, fidgeting).</summary>
        public float mood;
        public bool sleeping;
        public bool restless;
        /// <summary>Patients only (0..1): how unwell they look overall, how pale, how blue, how feverish.</summary>
        public float illness, pallor, cyanosis, fever;
        /// <summary>Debug preview (F6): forces every patient to look this ill; negative = off.</summary>
        public static float DebugIll = -1f;
        /// <summary>Optional point to look at (world space), e.g. the player walking past.</summary>
        public Vector3? lookAt;

        CharacterFactory.Rig r;
        string state = "Idle_Loop";
        float phase, seed, blinkTimer = 2f, blink, lookYaw, lookPitch, moodSm, sleepSm, illSm, palSm, cyaSm, fevSm;
        readonly Dictionary<Transform, Quaternion> target = new Dictionary<Transform, Quaternion>();
        float hipY, fade = 0.25f, glanceTimer, glanceYaw;

        public static CharacterAnimator Attach(GameObject character) => character ? character.GetComponent<CharacterAnimator>() : null;

        public void Init(CharacterFactory.Rig rig, float s)
        {
            r = rig;
            seed = s;
            chest = r.chest;
            hipY = r.hips.localPosition.y;
            blinkTimer = 1f + (s % 3f);
        }

        public void Play(string clip, float fadeTime = 0.25f, float startTime = 0f)
        {
            if (clip == state) return;
            state = clip;
            fade = Mathf.Max(0.05f, fadeTime);
            if (startTime > 0) phase = startTime;
        }

        void Set(Transform t, float x, float y, float z) { if (t) target[t] = Quaternion.Euler(x, y, z); }

        void Update()
        {
            if (r == null) return;
            float dt = Time.deltaTime;
            phase += dt * speed;
            float tt = Time.time * Mathf.Max(0.2f, speed) + seed;
            moodSm = Mathf.MoveTowards(moodSm, Mathf.Clamp01(mood), dt * 0.5f);
            sleepSm = Mathf.MoveTowards(sleepSm, sleeping ? 1f : 0f, dt * 0.8f);
            if (DebugIll >= 0f && r.patient) { illness = DebugIll; pallor = DebugIll * 0.8f; cyanosis = DebugIll > 0.9f ? 1f : 0f; fever = DebugIll > 0.4f && DebugIll < 0.9f ? 1f : 0f; sleeping = false; }
            illSm = Mathf.MoveTowards(illSm, Mathf.Clamp01(illness), dt * (DebugIll >= 0f ? 2f : 0.3f));
            palSm = Mathf.MoveTowards(palSm, Mathf.Clamp01(pallor), dt * 0.3f);
            cyaSm = Mathf.MoveTowards(cyaSm, Mathf.Clamp01(cyanosis), dt * 0.3f);
            fevSm = Mathf.MoveTowards(fevSm, Mathf.Clamp01(fever), dt * 0.3f);
            float distress = Mathf.Max(moodSm, illSm * 0.85f);

            bool sitting = state.StartsWith("Sitting");
            bool walking = state.StartsWith("Walk");
            bool jogging = state.StartsWith("Jog");
            bool talking = state.Contains("Talking");
            float hipTarget = sitting ? CharacterFactory.SeatHipY : CharacterFactory.HipY;
            float bob = 0f, squash = 0f;

            // ----- base pose: arms relaxed, legs straight
            float armOut = 7f + Mathf.Sin(tt * 0.9f) * 1.5f;
            Set(r.armL, 0, 0, -armOut); Set(r.armR, 0, 0, armOut);
            Set(r.elbowL, -8f, 0, 0); Set(r.elbowR, -8f, 0, 0);
            Set(r.legL, 0, 0, -1.5f); Set(r.legR, 0, 0, 1.5f);
            Set(r.kneeL, 0, 0, 0); Set(r.kneeR, 0, 0, 0);
            Set(r.footL, 0, 0, 0); Set(r.footR, 0, 0, 0);
            Set(r.spine, 0, 0, 0);
            Set(r.hips, 0, 0, 0);
            float headX = 0, headY = 0, headZ = 0;

            if (walking || jogging)
            {
                float freq = jogging ? 2.6f : 1.75f;
                float amp = jogging ? 42f : 27f;
                float p = phase * freq * Mathf.PI * 2f;
                float s = Mathf.Sin(p);
                Set(r.legL, s * amp, 0, -1f);
                Set(r.legR, -s * amp, 0, 1f);
                Set(r.kneeL, Mathf.Max(0, -Mathf.Cos(p)) * (jogging ? 75f : 40f), 0, 0);
                Set(r.kneeR, Mathf.Max(0, Mathf.Cos(p)) * (jogging ? 75f : 40f), 0, 0);
                Set(r.footL, -s * 10f, 0, 0);
                Set(r.footR, s * 10f, 0, 0);
                Set(r.armL, -s * amp * 0.9f, 0, -9f);
                Set(r.armR, s * amp * 0.9f, 0, 9f);
                Set(r.elbowL, jogging ? -80f : -18f - Mathf.Max(0, -s) * 20f, 0, 0);
                Set(r.elbowR, jogging ? -80f : -18f - Mathf.Max(0, s) * 20f, 0, 0);
                Set(r.spine, jogging ? 9f : 3f, s * (jogging ? 9f : 6f), 0);
                Set(r.hips, 0, -s * 5f, Mathf.Cos(p) * 2f);
                bob = Mathf.Abs(Mathf.Cos(p)) * (jogging ? 0.06f : 0.035f);
                squash = Mathf.Abs(Mathf.Cos(p)) * 0.04f;
                headX = jogging ? -6f : -2f;
            }
            else if (sitting)
            {
                Set(r.legL, -86f, -5f, -3f); Set(r.legR, -86f, 5f, 3f);
                Set(r.kneeL, 84f, 0, 0); Set(r.kneeR, 84f, 0, 0);
                Set(r.footL, 4f, 0, 0); Set(r.footR, 4f, 0, 0);
                Set(r.spine, 6f, 0, 0);
                if (talking)
                {
                    float g = Mathf.Sin(tt * 2.1f);
                    Set(r.armL, -35f + g * 10f, 10f, -12f); Set(r.armR, -45f - g * 14f, -10f, 14f);
                    Set(r.elbowL, -55f, 0, 0); Set(r.elbowR, -60f + g * 12f, 0, 0);
                    headY = Mathf.Sin(tt * 0.7f) * 18f;
                    headX = Mathf.Sin(tt * 3.1f) * 4f;
                }
                else
                {
                    // typing: forearms on the desk, little finger taps
                    float tap = Mathf.Sin(tt * 11f) * 3f;
                    Set(r.armL, -38f + tap, 12f, -8f); Set(r.armR, -38f - tap, -12f, 8f);
                    Set(r.elbowL, -62f, 0, 0); Set(r.elbowR, -62f, 0, 0);
                    headX = 6f + Mathf.Sin(tt * 0.4f) * 2f;
                    headY = Mathf.Sin(tt * 0.23f) * 8f;
                }
            }
            else if (talking)
            {
                float g = Mathf.Sin(tt * 2.3f), g2 = Mathf.Sin(tt * 1.7f + 1f);
                Set(r.armL, -20f - Mathf.Max(0, g2) * 30f, 15f, -12f);
                Set(r.armR, -30f - Mathf.Max(0, g) * 40f, -15f, 14f);
                Set(r.elbowL, -45f - g2 * 15f, 0, 0);
                Set(r.elbowR, -55f - g * 20f, 0, 0);
                Set(r.spine, 2f, g * 4f, 0);
                headX = Mathf.Sin(tt * 3.3f) * 5f;
                headY = Mathf.Sin(tt * 0.9f) * 10f;
                headZ = Mathf.Sin(tt * 1.3f) * 4f;
            }
            else
            {
                // idle: weight shift and the odd look around
                float w = Mathf.Sin(tt * 0.6f);
                Set(r.hips, 0, 0, w * 2f);
                Set(r.spine, 1.5f, 0, -w * 2.5f);
                Set(r.legL, 0, 0, -1.5f - w * 1.5f); Set(r.legR, 0, 0, 1.5f - w * 1.5f);
                glanceTimer -= dt;
                if (glanceTimer <= 0f)
                {
                    glanceTimer = 2.5f + Mathf.PerlinNoise(tt, seed) * 4f;
                    glanceYaw = (Mathf.PerlinNoise(seed, tt * 0.37f) - 0.5f) * 60f;
                }
                headY = glanceYaw;
                headX = Mathf.Sin(tt * 0.5f) * 3f;
            }

            if (moodSm > 0.4f && !walking && !jogging)
                headZ += Mathf.Sin(tt * 2.7f) * 5f * (moodSm - 0.4f) * 1.6f;
            if (restless)
            {
                headY += Mathf.Sin(tt * 2.3f) * 30f;
                headX += Mathf.Sin(tt * 3.1f) * 8f;
                Set(r.armR, -25f + Mathf.Sin(tt * 3.7f) * 25f, 0, 10f);
                Set(r.elbowR, -40f + Mathf.Sin(tt * 2.9f) * 30f, 0, 0);
            }

            // look at a point of interest (the player) when it is in front
            if (lookAt.HasValue && sleepSm < 0.5f && !restless)
            {
                var local = r.spine.InverseTransformPoint(lookAt.Value) - new Vector3(0, 0.72f, 0);
                float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                float pitch = -Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;
                if (Mathf.Abs(yaw) < 115f) { headY = Mathf.Clamp(yaw, -70f, 70f); headX = Mathf.Clamp(pitch, -30f, 25f); }
            }
            if (sleepSm > 0.5f) { headY = 14f * Mathf.Sign(Mathf.Sin(seed * 7f) + 0.01f); headX = -3f; headZ = 0; }
            if (illSm > 0.7f && !restless) { headY = Mathf.Lerp(headY, 22f * Mathf.Sign(Mathf.Sin(seed * 7f) + 0.01f), (illSm - 0.7f) * 3f); headZ += 6f * (illSm - 0.7f) * 3f; }

            lookYaw = Mathf.Lerp(lookYaw, headY, 1f - Mathf.Exp(-dt * 5f));
            lookPitch = Mathf.Lerp(lookPitch, headX, 1f - Mathf.Exp(-dt * 5f));
            Set(r.head, lookPitch * 0.6f, lookYaw * 0.65f, headZ);
            Set(r.neck, lookPitch * 0.4f, lookYaw * 0.35f, 0);

            // ----- apply with smoothing (also gives the fades between states)
            float k = 1f - Mathf.Exp(-dt / Mathf.Max(0.02f, fade) * 3f);
            foreach (var kv in target) kv.Key.localRotation = Quaternion.Slerp(kv.Key.localRotation, kv.Value, k);
            target.Clear();
            hipY = Mathf.Lerp(hipY, hipTarget, k);
            r.hips.localPosition = new Vector3(0, hipY + bob, 0);

            // breathing plus squash & stretch on the torso
            float breathRate = Mathf.Lerp(0.25f, 0.55f, moodSm) * (sleepSm > 0.5f ? 0.8f : 1f);
            float br = Mathf.Sin(Time.time * breathRate * Mathf.PI * 2f + seed) * Mathf.Lerp(0.018f, 0.035f, moodSm);
            r.chest.localScale = new Vector3(1f + br - squash * 0.5f, 1f + squash, 1f + br * 1.4f - squash * 0.5f);

            // ----- face
            blinkTimer -= dt;
            if (blinkTimer <= 0f) { blink = 1f; blinkTimer = 2f + Mathf.PerlinNoise(Time.time * 0.3f, seed) * 4f; }
            blink = Mathf.MoveTowards(blink, 0f, dt * 7f);
            float closed = Mathf.Max(Mathf.Sin(Mathf.Clamp01(blink) * Mathf.PI), sleepSm);
            float eyeY = Mathf.Lerp(Mathf.Lerp(1f, 0.42f, illSm), 0.08f, closed);
            r.eyeL.localScale = r.eyeR.localScale = new Vector3(1f, eyeY, 1f);
            // pupils lead the head turn a little
            float px = Mathf.Clamp((headY - lookYaw) * 0.0008f + lookYaw * 0.00015f, -0.015f, 0.015f);
            r.pupilL.localPosition = r.pupilR.localPosition = new Vector3(px, -0.005f, 0.02f);
            // brows: lifted when talking, knitted and tilted up in the middle when distressed
            float lift = (talking ? 0.012f * Mathf.Max(0, Mathf.Sin(tt * 2.6f)) : 0f) - sleepSm * 0.008f;
            float tilt = distress * 22f;
            r.browL.localPosition = new Vector3(-0.105f + distress * 0.012f, 0.318f + lift + distress * 0.008f, 0.212f);
            r.browR.localPosition = new Vector3(0.105f - distress * 0.012f, 0.318f + lift + distress * 0.008f, 0.212f);
            r.browL.localRotation = Quaternion.Euler(0, 0, -tilt);
            r.browR.localRotation = Quaternion.Euler(0, 0, tilt);
            // mouth: smile when calm, flat then frown when distressed, chatter when talking
            // very unwell patients breathe through an open mouth, in time with their breathing
            bool gasp = r.patient && illSm > 0.6f;
            bool open = (talking && Mathf.Sin(tt * 13f) + Mathf.Sin(tt * 7.3f) > 0.2f) || gasp;
            r.mouthOpen.gameObject.SetActive(open);
            if (gasp) r.mouthOpen.localScale = new Vector3(0.05f, 0.03f + Mathf.Max(0f, br) * 1.2f + (illSm - 0.6f) * 0.05f, 0.02f);
            else r.mouthOpen.localScale = new Vector3(0.065f, 0.045f, 0.02f);
            // patients never beam: a soft smile at best, flat when unwell, a frown when worse
            float calmCurve = r.patient ? 0.45f : 1f;
            float curve = Mathf.Lerp(calmCurve, -0.9f, distress);
            if (r.patient && illSm > 0.3f) curve = Mathf.Min(curve, Mathf.Lerp(0f, -0.9f, (illSm - 0.3f) / 0.7f));
            if (sleepSm > 0.5f && illSm < 0.3f) curve *= 0.4f;
            r.mouth.localScale = new Vector3(1f, Mathf.Max(0.15f, Mathf.Abs(curve)), 1f);
            r.mouth.localRotation = Quaternion.Euler(0, 0, curve < 0 ? 180f : 0f);
            r.mouth.localPosition = new Vector3(0, curve < 0 ? 0.09f : 0.112f, 0.208f);

            if (r.patient)
            {
                // pale and grey with shock or bleeding, a blue tinge with low oxygen, flushed and sweaty with fever
                var c = Color.Lerp(r.skin, new Color(0.8f, 0.79f, 0.74f) * Mathf.Max(0.55f, r.skin.grayscale + 0.15f), palSm * 0.5f);
                c = Color.Lerp(c, new Color(0.58f, 0.64f, 0.78f) * Mathf.Max(0.5f, r.skin.grayscale + 0.1f), cyaSm * 0.35f);
                c = Color.Lerp(c, new Color(0.9f, 0.45f, 0.4f), fevSm * 0.1f);
                r.skinMat.SetColor("_BaseColor", c);
                r.mouthMat.SetColor("_BaseColor", Color.Lerp(Color.Lerp(r.lips, new Color(0.45f, 0.35f, 0.38f), palSm * 0.6f), new Color(0.25f, 0.3f, 0.58f), cyaSm));
                var cheek = Color.Lerp(r.blush, c, Mathf.Max(palSm, cyaSm) * 0.9f);
                cheek = Color.Lerp(cheek, new Color(0.95f, 0.3f, 0.3f), fevSm * 0.7f);
                r.blushMat.SetColor("_BaseColor", cheek);
                bool sickFace = illSm > 0.35f;
                foreach (var g in r.sickBits) if (g.activeSelf != sickFace) g.SetActive(sickFace);
                bool sweaty = fevSm > 0.35f || (palSm > 0.5f && illSm > 0.5f);
                foreach (var g in r.sweatBits) if (g.activeSelf != sweaty) g.SetActive(sweaty);
            }
        }
    }
}
