#if PHYSGAME_TRIALS
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using Meadow.Movement;
using Meadow.Ui;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Physgame.Trials
{
    [DefaultExecutionOrder(200)]
    public sealed class DuoLink : MonoBehaviour
    {
        const int Port = 42561, InputSize = 21, PoseSize = 13 + 4 * 12 + 23 * 16;
        const int InputTag = 0x50474902, PoseTag = 0x50475002;
        const byte Reach = 1, Sprint = 2, Jump = 4, Flop = 8;
        const byte Held = 1, P1 = 2, P2 = 4, Slipped = 8, Limp = 16;
        enum Phase { Lobby, Listening, Dialing, Sync, Live, End }
        Phase phase;
        PartnerTrial pair;
        ExplorerRagdoll one, two;
        TcpListener listener;
        Socket socket;
        bool background;
        string address = "127.0.0.1", message = "";
        double lastRead, nextWrite, first, dialed;
        int incoming, outgoing, offset;
        int received, sent;
        readonly byte[] rx = new byte[PoseSize], tx = new byte[PoseSize];
        BinaryReader reader;
        BinaryWriter writer;
        byte status;
        Control local, remote;
        int epoch;
        bool expired, waitForRelease, releaseStep, sendRelease;
        internal void ResetGuest()
        {
            if (!Host || !Playing) return;
            ++epoch;
            remote = default;
            waitForRelease = releaseStep = true;
        }
        // Keep a release visible for at least one physics step, even after a batched re-press.
        internal bool ConsumeRelease()
        {
            Expire(Now - lastRead);
            if (!Host || !releaseStep) return false;
            releaseStep = false;
            return true;
        }
        void Expire(double silence)
        {
            if (Host && Playing && !expired && silence > .33)
            {
                ResetGuest();
                expired = true;
            }
        }
        readonly Transform[] points = new Transform[4], bones = new Transform[23];
        readonly Vector3[] from = new Vector3[4], to = new Vector3[4];
        readonly Quaternion[] prior = new Quaternion[23], next = new Quaternion[23];
        static double Now => Time.realtimeSinceStartupAsDouble;
        internal bool Host { get; private set; }
        internal bool Playing => phase == Phase.Live;

        struct Control
        {
            public Vector3 dir;
            public byte bits;
            public void Drive(ExplorerRagdoll hero)
            {
                hero.Wish = dir;
                hero.Sprint = (bits & Sprint) != 0;
                if ((bits & Jump) != 0) hero.RequestJump();
                if ((bits & Flop) != 0) hero.Flop();
                bits &= Reach | Sprint;
            }
        }

        void Start()
        {
            background = Application.runInBackground;
            Application.runInBackground = true;
            pair = gameObject.AddComponent<PartnerTrial>();
            pair.Link = this;
            reader = new BinaryReader(new MemoryStream(rx, false));
            writer = new BinaryWriter(new MemoryStream(tx, true));
        }

        internal void Attach(ExplorerRagdoll a, ExplorerRagdoll b)
        {
            one = a;
            two = b;
            string role = TrialDeck.Arg("-duo");
#if TRIAL_CHECK
            string check = TrialDeck.Arg("-multicheck");
            if (check == "host" || check == "guest") { proof = true; role = check; stall = TrialDeck.Arg("-stall")=="test"; }
#endif
            if (!Bind(a, 0, 0) || !Bind(b, 2, 10)) { End("Explorer skeleton mismatch."); return; }
            if (role == "host" || role == "guest") Begin(role == "host");
        }

        bool Bind(ExplorerRagdoll hero, int p, int r)
        {
            points[p] = hero.transform.Find("Torso");
            var hips = Array.Find(hero.GetComponentsInChildren<Transform>(), t => t.name == "Hips");
            if (!hips || !points[p]) return false;
            points[p + 1] = hips;
            var skeleton = hips.GetComponentsInChildren<Transform>();
            string[] names = { "Hips", "Head", "LeftUpperArm", "LeftLowerArm", "LeftUpperLeg",
                "LeftLowerLeg", "RightUpperArm", "RightLowerArm", "RightUpperLeg", "RightLowerLeg",
                "Ponytail1", "Ponytail2", "Ponytail3" };
            for (int i = 0; i < (p == 0 ? 10 : 13); i++)
            {
                bones[r + i] = Array.Find(skeleton, t => t.name == names[i]);
                if (!bones[r + i] && i < 10) return false;
            }
            return true;
        }

        // Keep the local meshes and skeletons. Only the host simulates physics.
        static void Mirror(ExplorerRagdoll hero)
        {
            hero.enabled = false;
            foreach (var joint in hero.GetComponentsInChildren<Joint>()) Destroy(joint);
            foreach (var body in hero.GetComponentsInChildren<Rigidbody>())
            {
                body.interpolation = RigidbodyInterpolation.None;
                body.collisionDetectionMode = CollisionDetectionMode.Discrete;
                body.detectCollisions = false;
                body.isKinematic = true;
            }
        }

        static bool Private(string value, out IPAddress ip)
        {
            if (!IPAddress.TryParse(value, out ip) || ip.AddressFamily != AddressFamily.InterNetwork ||
                ip.ToString() != value) return false;
            var b = ip.GetAddressBytes();
            return ip.Equals(IPAddress.Loopback) || b[0] == 10 ||
                (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168);
        }

        void Begin(bool host)
        {
            if (!Private(address, out var ip))
            {
                message = "Use 127.0.0.1 or a private IPv4 address.";
                return;
            }
            Host = host;
            dialed = Now;
            try
            {
                if (host)
                {
                    listener = new TcpListener(ip, Port);
                    listener.Start(1);
                    phase = Phase.Listening;
                }
                else
                {
                    socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                    socket.Blocking = false;
                    phase = Phase.Dialing;
                    try { socket.Connect(new IPEndPoint(ip, Port)); Connected(); }
                    catch (SocketException e) when (e.SocketErrorCode == SocketError.WouldBlock ||
                        e.SocketErrorCode == SocketError.InProgress || e.SocketErrorCode == SocketError.AlreadyInProgress) { }
                }
                Debug.Log("[Duo] " + phase + " TCP " + Port);
            }
            catch (SocketException ex) { End("Could not start. " + ex.SocketErrorCode); }
        }

        void Connected()
        {
            socket.NoDelay = true;
            socket.Blocking = false;
            lastRead = Now;
            phase = Phase.Sync;
            if (!Host) { Mirror(one); Mirror(two); }
        }

        void Close()
        {
            listener?.Stop();
            listener = null;
            socket?.Close();
            socket = null;
        }

        void OnDisable()
        {
            Close();
            Application.runInBackground = background;
        }

        void End(string reason)
        {
            message = reason;
            Debug.Log("[Duo] " + reason);
            phase = Phase.End;
            Close();
#if TRIAL_CHECK
            if (proof && !done) { Report(false); Application.Quit(2); }
#endif
        }

        void Update()
        {
            double now = Now;
#if TRIAL_CHECK
            if (done) { if (now > leaveAt) Application.Quit(0); return; }
            if (proof && one && now - dialed > 24) { End("Pair test timeout."); return; }
#endif
            try
            {
                if (phase == Phase.Listening && listener.Pending())
                {
                    socket = listener.AcceptSocket();
                    listener.Stop();
                    listener = null;
                    Connected();
                }
                else if (phase == Phase.Dialing)
                {
                    if (socket.Poll(0, SelectMode.SelectError)) { End("Host unavailable. Start Host first."); return; }
                    if (socket.Poll(0, SelectMode.SelectWrite)) Connected();
                    else if (now - dialed > 8) { End("Host unreachable."); return; }
                }
                if (!Playing && phase != Phase.Sync) return;
                if (now - lastRead > 5) { End("Connection timed out."); return; }
                Expire(now - lastRead);
                int size = Host ? InputSize : PoseSize;
                // Bound both work per frame and buffered bytes, even if the peer stalls mid-packet.
                for (int i = 0; i < 8; i++)
                {
                    int n = socket.Receive(rx, incoming, size - incoming, SocketFlags.None, out var result);
                    if (result == SocketError.WouldBlock) break;
                    if (result != SocketError.Success || n <= 0) { End("Peer disconnected."); return; }
                    incoming += n;
                    if (incoming < size) break;
                    incoming = 0;
                    if (!Read()) { End("Incompatible game data."); return; }
                    if (!Playing)
                    {
                        phase = Phase.Live;
                        first = now;
                        Debug.Log("[Duo] Connected as " + (Host ? "P1" : "P2"));
                    }
                    lastRead = now;
                }
                if (!Host && Playing) Render(Mathf.Clamp01((float)(now - lastRead) * 30));
            }
            catch (SocketException ex) { End("Connection ended. " + ex.SocketErrorCode); }
        }

        bool Read()
        {
            reader.BaseStream.Position = 0;
            if (reader.ReadInt32() != (Host ? InputTag : PoseTag) || reader.ReadInt32() != ++received)
                return false;
            byte flags = reader.ReadByte();
            int echoed = reader.ReadInt32();
#if TRIAL_CHECK
            if (proof)
            {
                if ((flags & 128) != 0) peerOK = true;
                flags &= 127;
            }
#endif
            if (Host)
            {
                Vector3 d = new Vector3(reader.ReadSingle(), 0, reader.ReadSingle());
                if (flags > 15 || !(d.sqrMagnitude <= 1.001f)) return false;
                if(echoed != epoch) return echoed >= 0 && echoed < epoch;
                expired = false;
                if ((flags & Reach) == 0)
                {
                    if ((remote.bits & Reach) != 0) releaseStep = true;
                    waitForRelease = false;
                }
                if (waitForRelease) flags &= unchecked((byte)~Reach);
                remote.dir = d;
                remote.bits = (byte)(flags | (remote.bits & (Jump | Flop)));
                return true;
            }
            if (echoed < epoch) return false;
            if (echoed != epoch) { local = default; sendRelease = false; }
            epoch = echoed;
            if (flags > 31) return false;
            status = flags;
            for (int i = 0; i < points.Length; i++)
            {
                from[i] = points[i].position;
                to[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                if (!(to[i].sqrMagnitude < 10000)) return false;
            }
            for (int i = 0; i < bones.Length; i++)
            {
                prior[i] = bones[i] ? bones[i].localRotation : Quaternion.identity;
                var q = new Quaternion(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                float mag = Quaternion.Dot(q, q);
                if (!(mag > .98f && mag < 1.02f)) return false;
                next[i] = q.normalized;
            }
            if (!Playing || (from[0] - to[0]).sqrMagnitude > 4 || (from[2] - to[2]).sqrMagnitude > 4)
            {
                Array.Copy(to, from, to.Length);
                Array.Copy(next, prior, next.Length);
            }
            return true;
        }

        void Render(float t)
        {
            for (int i = 0; i < points.Length; i++)
                points[i].position = Vector3.Lerp(from[i], to[i], t);
            for (int i = 0; i < bones.Length; i++)
                if (bones[i]) bones[i].localRotation = Quaternion.Slerp(prior[i], next[i], t);
        }

        internal void Play(float yaw, out bool a, out bool b)
        {
            var k = Keyboard.current;
            bool wasReaching=(local.bits & Reach)!=0;
            local.dir = Vector3.zero;
            local.bits &= Jump | Flop;
            if (k != null && Application.isFocused)
            {
                var wish = new Vector3((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), 0,
                    (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
                local.dir = Quaternion.Euler(0, yaw, 0) * wish.normalized;
                if (k.eKey.isPressed) local.bits |= Reach;
                if (k.leftShiftKey.isPressed || k.rightShiftKey.isPressed) local.bits |= Sprint;
                if (k.spaceKey.wasPressedThisFrame) local.bits |= Jump;
                if (k.qKey.wasPressedThisFrame) local.bits |= Flop;
            }
            else local.bits = 0;
#if TRIAL_CHECK
            if (proof) Script(Now - first);
#endif
            if (Host)
            {
                local.Drive(one);
                remote.Drive(two);
                a = (local.bits & Reach) != 0;
                b = !releaseStep && (remote.bits & Reach) != 0;
                status = (byte)((a ? P1 : 0) | (b ? P2 : 0));
            }
            else
            {
                if(wasReaching && (local.bits & Reach)==0) sendRelease=true;
                a = (status & P1) != 0;
                b = (status & P2) != 0;
            }
        }

        void Write()
        {
            writer.BaseStream.Position = 0;
            writer.Write(Host ? PoseTag : InputTag);
            writer.Write(++sent);
            byte flags = Host ? status : local.bits;
            if(!Host && sendRelease){ flags &= unchecked((byte)~Reach); sendRelease=false; }
#if TRIAL_CHECK
            if (proof && verified) flags |= 128;
#endif
            writer.Write(flags);
            writer.Write(epoch);
            if (!Host)
            {
                writer.Write(local.dir.x);
                writer.Write(local.dir.z);
                local.bits &= Reach | Sprint;
            }
            else
            {
                foreach (var item in points)
                {
                    var p = item.position;
                    writer.Write(p.x); writer.Write(p.y); writer.Write(p.z);
                }
                foreach (var item in bones)
                {
                    var q = item ? item.localRotation : Quaternion.identity;
                    writer.Write(q.x); writer.Write(q.y); writer.Write(q.z); writer.Write(q.w);
                }
            }
            offset = 0;
            outgoing = (int)writer.BaseStream.Position;
        }

        void LateUpdate()
        {
            if (!Playing && phase != Phase.Sync) return;
            if (Host)
            {
                if (pair.Holding) status |= Held;
                if (one.Limp || two.Limp) status |= Limp;
                if (pair.Blocked) status |= Slipped;
            }
#if TRIAL_CHECK
            if (done) return;
            if (proof && Playing) Evaluate(Now - first);
            if (stall && !Host && Playing && Now-first>1.75 && Now-first<2.5) return;
#endif
            if (outgoing == 0 && Now >= nextWrite)
            {
                Write();
                nextWrite = Now + 1.0 / 30;
            }
            if (outgoing == 0) return;
            try
            {
                int n = socket.Send(tx, offset, outgoing, SocketFlags.None, out var result);
                if (result == SocketError.WouldBlock) return;
                if (result != SocketError.Success || n <= 0) { End("Send failed."); return; }
                offset += n;
                outgoing -= n;
#if TRIAL_CHECK
                if (proof && verified && peerOK && outgoing == 0 && (tx[8] & 128) != 0)
                {
                    done = true;
                    leaveAt = Now + .45;
                    Report(true);
                }
#endif
            }
            catch (SocketException ex) { End("Connection ended. " + ex.SocketErrorCode); }
        }
        void OnGUI()
        {
            if (Playing || !one) return;
            var old=GUI.matrix;
            var oldFont=GUI.skin.font;
            MeadowUi.Begin(out float w,out float h);
            var rect=new Rect(w*.5f-262,h*.5f-137,524,274);
            MeadowUi.Plate(rect);
            float x=rect.x+23,y=rect.y+19;
            MeadowUi.Head(new Rect(x,y,469,36),"NETWORK CO-OP",28,MeadowUi.Amber);
            MeadowUi.Text(new Rect(x,y+41,475,24),"Trusted LAN only. Enter the host PC's private IPv4 on both PCs.",16,MeadowUi.Paper);
            if(phase==Phase.Lobby){
                address=GUI.TextField(new Rect(x,y+77,470,36),address,15);
                if(GUI.Button(new Rect(x,y+127,226,41),"HOST   /   P1"))Begin(true);
                if(GUI.Button(new Rect(x+244,y+127,226,41),"JOIN   /   P2"))Begin(false);
            }else{
                string state=phase==Phase.End?"Session ended":phase==Phase.Listening?"Waiting for player 2":"Connecting";
                MeadowUi.Head(new Rect(x,y+91,475,44),state+"   "+address,21,MeadowUi.Paper);
                if(GUI.Button(new Rect(x,y+137,230,35),"Back to lobby"))TrialDeck.Current.Open(TrialDeck.Current.active);
            }
            MeadowUi.Text(new Rect(x,y+184,485,25),message.Length>0?message:"127.0.0.1 for this PC only. TCP 42561. No account required.",16,MeadowUi.Paper);
            MeadowUi.Text(new Rect(x,y+216,468,22),"F1   Return to trials",15,MeadowUi.Muted);
            GUI.matrix=old;
            GUI.skin.font=oldFont;
        }
        internal void Hud(float w,float h,bool a,bool b,bool blocked)
        {
            var r=new Rect(w*.5f-267,h-92,534,81);
            MeadowUi.Plate(r);
            string label=(status&Held)!=0?"HOLDING":blocked || (status&Slipped)!=0 || (Host && waitForRelease) || (!Host && (local.bits&Reach)!=0 && !b)?"RELEASE E":a&&b?"MOVE CLOSER":"BOTH HOLD E";
            MeadowUi.Head(new Rect(r.x+15,r.y+11,510,26),(Host?"HOST   P1":"GUEST   P2")+"     /     "+label,20,MeadowUi.Amber);
            MeadowUi.Text(new Rect(r.x+15,r.y+43,511,24),"WASD  move     Space  jump     Q  flop     E  grip     R  host reset",16,MeadowUi.Paper);
        }
#if TRIAL_CHECK
        bool proof,done,verified,peerOK,seenReach,seenGrip,seenRelease,started;
        bool stall,expiredClean,regripped,staleHold;
        double leaveAt;
        float initialZ,travel;
        void Script(double t)
        {
            local.bits=t>=.7 && t<2.7 ? Reach : (byte)0;
            local.dir=!Host && t>3.2 && t<4.6 ? Vector3.forward : Vector3.zero;
            if(stall){
                local.bits=(t>=.7 && t<3.35 || t>=3.8 && t<5.3) ? Reach : (byte)0;
                local.dir=!Host && t>5.7 && t<7 ? Vector3.forward : Vector3.zero;
            }
        }
        void Evaluate(double t)
        {
            if(!started){started=true;initialZ=points[2].position.z;}
            if((status&(P1|P2))==(P1|P2))seenReach=true;
            if(Host?pair.Holding:(status&Held)!=0)seenGrip=true;
            if(seenGrip && (status&(P1|P2|Held))==0)seenRelease=true;
            travel=Mathf.Max(travel,points[2].position.z-initialZ);
            verified=t>5 && received>35 && seenReach && seenGrip && seenRelease && travel>.45f;
            if(stall){
                if(t>2.7 && t<3.2 && epoch>0 && seenGrip){
                    if((status & (Held|P2))!=0) staleHold=true;
                    else expiredClean=true;
                }
                if(expiredClean && t>3.85 && t<5.3 && (status&Held)!=0) regripped=true;
                verified &= t>7.25 && expiredClean && regripped && !staleHold;
            }
        }
        void Report(bool passed)
        {
            if(stall) Debug.Log($"[Stall] epoch={epoch} clear={expiredClean} stale={staleHold} regrip={regripped}");
            Debug.Log($"[Duo] {(passed?"PASS":"FAIL")} host={Host} sent={sent} received={received} reach={seenReach} grip={seenGrip} release={seenRelease} guestMotion={travel:F2} m");
        }
#endif
    }
}

#endif
