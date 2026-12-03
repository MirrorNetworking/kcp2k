// test some of the internal Kcp.cs functions to guarantee stability.
using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace kcp2k.Tests
{
    public class KcpTests
    {
        [Test]
        public void InsertSegmentInReceiveBuffer()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // insert '1' should insert into empty buffer
            Segment one = new Segment{sn=1};
            kcp.InsertSegmentInReceiveBuffer(one);
            Assert.That(kcp.rcv_buf.Count, Is.EqualTo(1));
            Assert.That(kcp.rcv_buf[0], Is.EqualTo(one));

            // insert '3' should insert after '1'
            Segment three = new Segment{sn=3};
            kcp.InsertSegmentInReceiveBuffer(three);
            Assert.That(kcp.rcv_buf.Count, Is.EqualTo(2));
            Assert.That(kcp.rcv_buf[0], Is.EqualTo(one));
            Assert.That(kcp.rcv_buf[1], Is.EqualTo(three));

            // insert '2' should insert before '3'
            Segment two = new Segment{sn=2};
            kcp.InsertSegmentInReceiveBuffer(two);
            Assert.That(kcp.rcv_buf.Count, Is.EqualTo(3));
            Assert.That(kcp.rcv_buf[0], Is.EqualTo(one));
            Assert.That(kcp.rcv_buf[1], Is.EqualTo(two));
            Assert.That(kcp.rcv_buf[2], Is.EqualTo(three));

            // insert '0' should insert before '1'
            Segment zero = new Segment{sn=0};
            kcp.InsertSegmentInReceiveBuffer(zero);
            Assert.That(kcp.rcv_buf.Count, Is.EqualTo(4));
            Assert.That(kcp.rcv_buf[0], Is.EqualTo(zero));
            Assert.That(kcp.rcv_buf[1], Is.EqualTo(one));
            Assert.That(kcp.rcv_buf[2], Is.EqualTo(two));
            Assert.That(kcp.rcv_buf[3], Is.EqualTo(three));

            // insert '2' again should do nothing because duplicate
            Segment two_again = new Segment{sn=2};
            kcp.InsertSegmentInReceiveBuffer(two_again);
            Assert.That(kcp.rcv_buf.Count, Is.EqualTo(4));
            Assert.That(kcp.rcv_buf[0], Is.EqualTo(zero));
            Assert.That(kcp.rcv_buf[1], Is.EqualTo(one));
            Assert.That(kcp.rcv_buf[2], Is.EqualTo(two));
            Assert.That(kcp.rcv_buf[3], Is.EqualTo(three));
        }

        [Test]
        public void ParseAckFirst()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // insert three segments into send buffer
            Segment one = new Segment{sn=1};
            Segment two = new Segment{sn=2};
            Segment three = new Segment{sn=3};
            kcp.snd_buf.Add(one);
            kcp.snd_buf.Add(two);
            kcp.snd_buf.Add(three);

            // parse ack only removes if sn < snd_nxt
            kcp.snd_nxt = 999;

            // parse ack with sn == 3, should remove the last segment
            kcp.ParseAck(1);
            Assert.That(kcp.snd_buf.Count, Is.EqualTo(2));
            Assert.That(kcp.snd_buf[0], Is.EqualTo(two));
            Assert.That(kcp.snd_buf[1], Is.EqualTo(three));
        }

        [Test]
        public void ParseAckMiddle()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // insert three segments into send buffer
            Segment one = new Segment{sn=1};
            kcp.snd_buf.Add(one);
            Segment two = new Segment{sn=2};
            kcp.snd_buf.Add(two);
            Segment three = new Segment{sn=3};
            kcp.snd_buf.Add(three);

            // parse ack only removes if sn < snd_nxt
            kcp.snd_nxt = 999;

            // parse ack with sn == 2, should remove the middle segment
            kcp.ParseAck(2);
            Assert.That(kcp.snd_buf.Count, Is.EqualTo(2));
            Assert.That(kcp.snd_buf[0], Is.EqualTo(one));
            Assert.That(kcp.snd_buf[1], Is.EqualTo(three));
        }

        [Test]
        public void ParseAckLast()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // insert three segments into send buffer
            Segment one = new Segment{sn=1};
            kcp.snd_buf.Add(one);
            Segment two = new Segment{sn=2};
            kcp.snd_buf.Add(two);
            Segment three = new Segment{sn=3};
            kcp.snd_buf.Add(three);

            // parse ack only removes if sn < snd_nxt
            kcp.snd_nxt = 999;

            // parse ack with sn == 3, should remove the last segment
            kcp.ParseAck(3);
            Assert.That(kcp.snd_buf.Count, Is.EqualTo(2));
            Assert.That(kcp.snd_buf[0], Is.EqualTo(one));
            Assert.That(kcp.snd_buf[1], Is.EqualTo(two));
        }

        [Test]
        public void ParseAckSndNxtSmaller()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // insert three segments into send buffer
            Segment one = new Segment{sn=1};
            kcp.snd_buf.Add(one);
            Segment two = new Segment{sn=2};
            kcp.snd_buf.Add(two);
            Segment three = new Segment{sn=3};
            kcp.snd_buf.Add(three);

            // parse ack only removes if sn < snd_nxt.
            // it should do nothing if snd_nxt is <= sn
            kcp.snd_nxt = 1;

            // parse ack should not remove anything
            kcp.ParseAck(1);
            Assert.That(kcp.snd_buf.Count, Is.EqualTo(3));
            Assert.That(kcp.snd_buf[0], Is.EqualTo(one));
            Assert.That(kcp.snd_buf[1], Is.EqualTo(two));
            Assert.That(kcp.snd_buf[2], Is.EqualTo(three));
        }

        // test with empty buffer
        [Test]
        public void ParseUna_Empty()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // parse_una should remove all segments < una from send buffer
            kcp.ParseUna(2);
            Assert.That(kcp.snd_buf.Count, Is.EqualTo(0));
        }

        // test where no elements should be removed
        [Test]
        public void ParseUna_None()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // insert three segments into send buffer
            Segment one = new Segment{sn=1};
            kcp.snd_buf.Add(one);
            Segment two = new Segment{sn=2};
            kcp.snd_buf.Add(two);
            Segment three = new Segment{sn=3};
            kcp.snd_buf.Add(three);

            // parse_una should remove all segments < una from send buffer
            kcp.ParseUna(1);
            Assert.That(kcp.snd_buf.Count, Is.EqualTo(3));
            Assert.That(kcp.snd_buf[0], Is.EqualTo(one));
            Assert.That(kcp.snd_buf[1], Is.EqualTo(two));
            Assert.That(kcp.snd_buf[2], Is.EqualTo(three));
        }

        // test where some elements should be removed
        [Test]
        public void ParseUna_Some()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // insert three segments into send buffer
            Segment one = new Segment{sn=1};
            kcp.snd_buf.Add(one);
            Segment two = new Segment{sn=2};
            kcp.snd_buf.Add(two);
            Segment three = new Segment{sn=3};
            kcp.snd_buf.Add(three);

            // parse_una should remove all segments < una from send buffer
            kcp.ParseUna(2);
            Assert.That(kcp.snd_buf.Count, Is.EqualTo(2));
            Assert.That(kcp.snd_buf[0], Is.EqualTo(two));
            Assert.That(kcp.snd_buf[1], Is.EqualTo(three));
        }

        // test where all elements should be removed
        [Test]
        public void ParseUna_All()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // insert three segments into send buffer
            Segment one = new Segment{sn=1};
            kcp.snd_buf.Add(one);
            Segment two = new Segment{sn=2};
            kcp.snd_buf.Add(two);
            Segment three = new Segment{sn=3};
            kcp.snd_buf.Add(three);

            // parse_una should remove all segments < una from send buffer
            kcp.ParseUna(4);
            Assert.That(kcp.snd_buf.Count, Is.EqualTo(0));
        }

        // test with no elements in send buffer
        [Test]
        public void ParseFastack_Empty()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            kcp.snd_una = 1; // == sn to ensure <= is checked
            kcp.snd_nxt = 2; // sn + 1 to ensure < is checked

            kcp.ParseFastack(1, 0);
            Assert.That(kcp.snd_buf.Count, Is.EqualTo(0));
        }

        // test where no elements should be counted
        [Test]
        public void ParseFastAck_None()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // insert three segments into send buffer
            Segment one = new Segment{sn=2};
            kcp.snd_buf.Add(one);
            Segment two = new Segment{sn=3};
            kcp.snd_buf.Add(two);
            Segment three = new Segment{sn=4};
            kcp.snd_buf.Add(three);

            // sn needs to be between snd_una and snd_nxt
            kcp.snd_una = 1; // == sn to ensure <= is checked
            kcp.snd_nxt = 2; // sn + 1 to ensure < is checked

            // only segments with seg.sn < sn should have their fastack incremented
            // in this case, none
            kcp.ParseFastack(1, 0);
            Assert.That(kcp.snd_buf.Count, Is.EqualTo(3));
            Assert.That(kcp.snd_buf[0].fastack, Is.EqualTo(0));
            Assert.That(kcp.snd_buf[1].fastack, Is.EqualTo(0));
            Assert.That(kcp.snd_buf[2].fastack, Is.EqualTo(0));
        }

        // test where some elements should be counted
        [Test]
        public void ParseFastAck_Some()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // insert three segments into send buffer
            Segment one = new Segment{sn=2};
            kcp.snd_buf.Add(one);
            Segment two = new Segment{sn=3};
            kcp.snd_buf.Add(two);
            Segment three = new Segment{sn=4};
            kcp.snd_buf.Add(three);

            // sn needs to be between snd_una and snd_nxt
            kcp.snd_una = 3; // == sn to ensure <= is checked
            kcp.snd_nxt = 4; // sn + 1 to ensure < is checked

            // only segments with seg.sn < sn should have their fastack incremented
            kcp.ParseFastack(3, 0);
            Assert.That(kcp.snd_buf.Count, Is.EqualTo(3));
            Assert.That(kcp.snd_buf[0].fastack, Is.EqualTo(1));
            Assert.That(kcp.snd_buf[1].fastack, Is.EqualTo(0));
            Assert.That(kcp.snd_buf[2].fastack, Is.EqualTo(0));
        }

        // test where all elements should be counted
        [Test]
        public void ParseFastAck_All()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // insert three segments into send buffer
            Segment one = new Segment{sn=2};
            kcp.snd_buf.Add(one);
            Segment two = new Segment{sn=3};
            kcp.snd_buf.Add(two);
            Segment three = new Segment{sn=4};
            kcp.snd_buf.Add(three);

            // sn needs to be between snd_una and snd_nxt
            kcp.snd_una = 5; // == sn to ensure <= is checked
            kcp.snd_nxt = 6; // sn + 1 to ensure < is checked

            // only segments with seg.sn < sn should have their fastack incremented
            // in this case, all
            kcp.ParseFastack(5, 0);
            Assert.That(kcp.snd_buf.Count, Is.EqualTo(3));
            Assert.That(kcp.snd_buf[0].fastack, Is.EqualTo(1));
            Assert.That(kcp.snd_buf[1].fastack, Is.EqualTo(1));
            Assert.That(kcp.snd_buf[2].fastack, Is.EqualTo(1));
        }

        // peek without any messages in the receive queue
        [Test]
        public void PeekSize_Empty()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // peek should indicate empty size
            Assert.That(kcp.PeekSize(), Is.EqualTo(-1));
        }

        // peek with a complete unfragmented message in the receive queue
        [Test]
        public void PeekSize_Unfragmented()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // insert a small unfragmented message
            Segment seg = new Segment();
            seg.frg = 0; // frg == 0 indicates unfragmented message
            seg.data.Position = 42;
            kcp.rcv_queue.Enqueue(seg);

            // peek should get the unfragmented message's size
            Assert.That(kcp.PeekSize(), Is.EqualTo(42));
        }

        // peek with an incomplete fragmented message in the receive queue
        [Test]
        public void PeekSize_Fragmented_Incomplete()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // insert only one fragment of a two fragment message
            Segment part1 = new Segment();
            part1.frg = 1; // first segment's .frg indicates the last .frg number. total: 1,0
            part1.data.Position = 42; // set some data
            kcp.rcv_queue.Enqueue(part1);

            // peek should indicate incomplete fragments
            Assert.That(kcp.PeekSize(), Is.EqualTo(-1));
        }

        // peek with a complete fragmented message in the receive queue
        [Test]
        public void PeekSize_Fragmented_Complete()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // insert only one fragment of a two fragment message
            Segment part1 = new Segment();
            part1.frg = 1; // first segment's .frg indicates the last .frg number. total: 1,0
            part1.data.Position = 42; // set some data
            kcp.rcv_queue.Enqueue(part1);

            Segment part2 = new Segment();
            part2.frg = 0; // fragment count in reverse
            part2.data.Position = 11; // set some data
            kcp.rcv_queue.Enqueue(part2);

            // peek should peek through all fragments to calculate the whole message's size
            Assert.That(kcp.PeekSize(), Is.EqualTo(42 + 11));
        }

        [Test]
        public void WaitSnd()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // add some to send buffer and send buffer and queue
            kcp.snd_buf.Add(new Segment());
            kcp.snd_buf.Add(new Segment());
            kcp.snd_queue.Enqueue(new Segment());

            // WaitSnd should be send buffer + queue
            Assert.That(kcp.WaitSnd, Is.EqualTo(3));
        }

        [Test]
        public void WndUnused()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // add a few entries into receive queue
            kcp.rcv_queue.Enqueue(new Segment());
            kcp.rcv_queue.Enqueue(new Segment());
            kcp.rcv_queue.Enqueue(new Segment());

            // unused should be window size - queue size
            Assert.That(kcp.WndUnused(), Is.EqualTo(kcp.rcv_wnd - 3));
        }

        [Test]
        public void ShrinkBufFilledSendBuffer()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // add some to send buffer and send queue
            kcp.snd_buf.Add(new Segment{sn=2});
            kcp.snd_buf.Add(new Segment{sn=3});

            // ShrinkBuf should set snd_una to first send buffer element's 'sn'
            kcp.ShrinkBuf();
            Assert.That(kcp.snd_una, Is.EqualTo(2));
        }

        [Test]
        public void ShrinkBufEmptySendBuffer()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // ShrinkBuf with empty send buffer should set snd_una to snd_nxt
            kcp.snd_nxt = 42;
            kcp.ShrinkBuf();
            Assert.That(kcp.snd_una, Is.EqualTo(42));
        }

        [Test]
        public void SetMtu()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // set an allowed MTU that's smaller than default
            kcp.SetMtu(500);
            Assert.That(kcp.mtu, Is.EqualTo(500));
            Assert.That(kcp.buffer.Length, Is.GreaterThanOrEqualTo(500));

            // set an allowed MTU that's larger than default
            kcp.SetMtu(5000);
            Assert.That(kcp.mtu, Is.EqualTo(5000));
            Assert.That(kcp.buffer.Length, Is.GreaterThanOrEqualTo(5000));
        }

        [Test]
        public void SetNoDelay()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // enable nodelay with specific settings
            kcp.SetNoDelay(1, 11, 2, true);
            Assert.That(kcp.nodelay, Is.EqualTo(1));
            Assert.That(kcp.rx_minrto, Is.EqualTo(Kcp.RTO_NDL));
            Assert.That(kcp.interval, Is.EqualTo(11));
            Assert.That(kcp.fastresend, Is.EqualTo(2));
            Assert.That(kcp.nocwnd, Is.EqualTo(true));

            // disable nodelay with specific settings
            kcp.SetNoDelay(0, 22, 0, false);
            Assert.That(kcp.nodelay, Is.EqualTo(0));
            Assert.That(kcp.rx_minrto, Is.EqualTo(Kcp.RTO_MIN));
            Assert.That(kcp.interval, Is.EqualTo(22));
            Assert.That(kcp.fastresend, Is.EqualTo(0));
            Assert.That(kcp.nocwnd, Is.EqualTo(false));
        }

        [Test]
        public void SetIntervalTooSmall()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // setting a too small interval should limit it to 10
            kcp.SetInterval(0);
            Assert.That(kcp.interval, Is.EqualTo(10));
        }

        [Test]
        public void SetInterval()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // set interval
            kcp.SetInterval(2500);
            Assert.That(kcp.interval, Is.EqualTo(2500));
        }

        [Test]
        public void SetIntervalTooBig()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // setting a too big interval should limit it to 5000
            kcp.SetInterval(9999);
            Assert.That(kcp.interval, Is.EqualTo(5000));
        }

        [Test]
        public void SetWindowSize()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // set an allowed window size
            kcp.SetWindowSize(42, 512);
            Assert.That(kcp.snd_wnd, Is.EqualTo(42));
            Assert.That(kcp.rcv_wnd, Is.EqualTo(512));
        }

        [Test]
        public void SetWindowSizeWithTooSmallReceiveWindow()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // set window size with receive window < max fragment size (WND_RCV)
            kcp.SetWindowSize(42, Kcp.WND_RCV - 1);
            Assert.That(kcp.snd_wnd, Is.EqualTo(42));
            Assert.That(kcp.rcv_wnd, Is.EqualTo(Kcp.WND_RCV));
        }

        [Test]
        public void Check()
        {
            void Output(byte[] data, int len) {}

            // setup KCP
            Kcp kcp = new Kcp(0, Output);

            // update at time = 1
            kcp.Update(1);

            // check at time = 2
            uint next = kcp.Check(2);

            // check returns 'ts_flush + interval', or in other words,
            // 'interval' seconds after UPDATE was called. so 1+100 = 101.
            Assert.That(next, Is.EqualTo(1 + kcp.interval));
        }

        static void WriteSegmentData(Segment seg, byte[] payload)
        {
            seg.data.SetLength(0);
            seg.data.Write(payload, 0, payload.Length);
        }

        static void Pump(Kcp a, Kcp b, Queue<byte[]> a2b, Queue<byte[]> b2a, ref uint time)
        {
            a.Update(time);
            while (a2b.Count > 0)
            {
                byte[] packet = a2b.Dequeue();
                b.Input(packet, 0, packet.Length);
            }

            b.Update(time);
            while (b2a.Count > 0)
            {
                byte[] packet = b2a.Dequeue();
                a.Input(packet, 0, packet.Length);
            }

            time += 10;
        }

        static List<byte[]> PumpUntilReceive(Kcp sender, Kcp receiver, Queue<byte[]> a2b, Queue<byte[]> b2a, int bufferSize, int maxTicks = 4000)
        {
            uint time = 1;
            List<byte[]> received = new List<byte[]>();
            byte[] buffer = new byte[bufferSize];

            for (int i = 0; i < maxTicks; ++i)
            {
                Pump(sender, receiver, a2b, b2a, ref time);

                while (true)
                {
                    int size = receiver.PeekSize();
                    if (size <= 0) break;
                    int n = receiver.Receive(buffer, buffer.Length);
                    if (n <= 0) break;
                    byte[] msg = new byte[n];
                    Buffer.BlockCopy(buffer, 0, msg, 0, n);
                    received.Add(msg);
                }
            }

            return received;
        }

        static void Pair(out Kcp sender, out Kcp receiver, out Queue<byte[]> a2b, out Queue<byte[]> b2a)
        {
            Queue<byte[]> toReceiver = new Queue<byte[]>();
            Queue<byte[]> toSender = new Queue<byte[]>();

            sender = new Kcp(1, (data, len) =>
            {
                byte[] copy = new byte[len];
                Buffer.BlockCopy(data, 0, copy, 0, len);
                toReceiver.Enqueue(copy);
            });
            receiver = new Kcp(1, (data, len) =>
            {
                byte[] copy = new byte[len];
                Buffer.BlockCopy(data, 0, copy, 0, len);
                toSender.Enqueue(copy);
            });

            a2b = toReceiver;
            b2a = toSender;
        }

        // if the first queued message needs more fragments than rcv_wnd, PeekSize
        // used to return -1 forever. a later complete message must still be readable,
        // and a leftover tail of the oversized message must not be delivered.
        [Test]
        public void PeekSize_Fragmented_Unassemblable_DoesNotDeliverTailOrBlockLaterMessage()
        {
            void Output(byte[] data, int len) {}

            Kcp kcp = new Kcp(0, Output);
            kcp.rcv_wnd = 4;
            kcp.rcv_nxt = 6;

            // oversized message claims 6 fragments, but only 4 fit in rcv_wnd.
            for (int i = 0; i < 4; ++i)
            {
                Segment part = new Segment();
                part.sn = (uint)i;
                part.frg = (uint)(5 - i);
                WriteSegmentData(part, new byte[] { (byte)(0xA0 + i) });
                kcp.rcv_queue.Enqueue(part);
            }

            // leftover tail still sitting in rcv_buf, plus a later complete message.
            Segment tailA = new Segment();
            tailA.sn = 4;
            tailA.frg = 1;
            WriteSegmentData(tailA, new byte[] { 0xB0 });
            kcp.InsertSegmentInReceiveBuffer(tailA);

            Segment tailB = new Segment();
            tailB.sn = 5;
            tailB.frg = 0;
            WriteSegmentData(tailB, new byte[] { 0xB1 });
            kcp.InsertSegmentInReceiveBuffer(tailB);

            byte[] followUp = { 0x11, 0x22, 0x33, 0x44, 0x55 };
            Segment later = new Segment();
            later.sn = 6;
            later.frg = 0;
            WriteSegmentData(later, followUp);
            kcp.InsertSegmentInReceiveBuffer(later);

            // PeekSize must skip the unassemblable message and the leftover tail,
            // then report the later complete message.
            Assert.That(kcp.PeekSize(), Is.EqualTo(followUp.Length));

            byte[] buffer = new byte[32];
            int n = kcp.Receive(buffer, buffer.Length);
            Assert.That(n, Is.EqualTo(followUp.Length));
            byte[] got = new byte[n];
            Buffer.BlockCopy(buffer, 0, got, 0, n);
            Assert.That(got, Is.EqualTo(followUp));
            Assert.That(kcp.PeekSize(), Is.EqualTo(-1));
            Assert.That(kcp.rcv_nxt, Is.EqualTo(7));
        }

        // a crafted high frg on a single segment must not skip a later valid message
        // that is already in the receive queue.
        [Test]
        public void PeekSize_ImpossibleFragment_DoesNotSkipLaterPresentMessage()
        {
            void Output(byte[] data, int len) {}

            Kcp kcp = new Kcp(0, Output);

            byte[] first = { 0x11, 0x22, 0x33, 0x44 };
            Segment part1 = new Segment();
            part1.sn = 0;
            part1.frg = 0;
            WriteSegmentData(part1, first);
            kcp.rcv_queue.Enqueue(part1);

            Segment poison = new Segment();
            poison.sn = 1;
            poison.frg = 255;
            WriteSegmentData(poison, new byte[] { 0xEE });
            kcp.rcv_queue.Enqueue(poison);

            byte[] second = { 0x01, 0x02, 0x03, 0x04 };
            Segment part2 = new Segment();
            part2.sn = 2;
            part2.frg = 0;
            WriteSegmentData(part2, second);
            kcp.rcv_queue.Enqueue(part2);

            kcp.rcv_nxt = 3;

            byte[] buffer = new byte[32];
            int n = kcp.Receive(buffer, buffer.Length);
            Assert.That(n, Is.EqualTo(first.Length));
            byte[] got = new byte[n];
            Buffer.BlockCopy(buffer, 0, got, 0, n);
            Assert.That(got, Is.EqualTo(first));

            n = kcp.Receive(buffer, buffer.Length);
            Assert.That(n, Is.EqualTo(second.Length));
            got = new byte[n];
            Buffer.BlockCopy(buffer, 0, got, 0, n);
            Assert.That(got, Is.EqualTo(second));
            Assert.That(kcp.PeekSize(), Is.EqualTo(-1));
        }

        // incomplete messages that still fit in the window must keep waiting.
        [Test]
        public void PeekSize_Fragmented_IncompleteButFitsWindow_StillWaits()
        {
            void Output(byte[] data, int len) {}

            Kcp kcp = new Kcp(0, Output);
            kcp.rcv_wnd = 4;

            Segment part1 = new Segment();
            part1.sn = 0;
            part1.frg = 3; // four fragments, which fits rcv_wnd
            part1.data.Position = 10;
            kcp.rcv_queue.Enqueue(part1);

            Segment part2 = new Segment();
            part2.sn = 1;
            part2.frg = 2;
            part2.data.Position = 10;
            kcp.rcv_queue.Enqueue(part2);

            Assert.That(kcp.PeekSize(), Is.EqualTo(-1));
            Assert.That(kcp.rcv_queue.Count, Is.EqualTo(2));
        }

        // sender with a larger receive window can emit more fragments than the
        // receiver can hold. the oversized message must not block a later one.
        [Test]
        public void Receive_HeadFragmentsExceedWindow_AllowsLaterMessage()
        {
            Pair(out Kcp sender, out Kcp receiver, out Queue<byte[]> a2b, out Queue<byte[]> b2a);

            sender.SetWindowSize(256, 256);
            sender.SetNoDelay(1, 10, 2, true);
            receiver.SetNoDelay(1, 10, 2, true);

            int fragmentCount = Kcp.WND_RCV + 20;
            byte[] oversized = new byte[fragmentCount * (int)sender.mss];
            for (int i = 0; i < oversized.Length; ++i)
                oversized[i] = (byte)(i * 3);

            byte[] followUp = new byte[500];
            for (int i = 0; i < followUp.Length; ++i)
                followUp[i] = 0x5A;

            Assert.That(sender.Send(oversized, 0, oversized.Length), Is.EqualTo(0));
            Assert.That(sender.Send(followUp, 0, followUp.Length), Is.EqualTo(0));

            List<byte[]> received = PumpUntilReceive(sender, receiver, a2b, b2a, oversized.Length + 1024);

            Assert.That(received.Count, Is.EqualTo(1), "the follow-up message should be readable after the unassemblable head is skipped");
            Assert.That(received[0], Is.EqualTo(followUp));
            Assert.That(receiver.PeekSize(), Is.EqualTo(-1));
        }

        // a fragmented message that still fits in the receive window must be
        // reassembled instead of being discarded by the unassemblable-head path.
        [Test]
        public void Receive_FragmentedMessageWithinWindow_IsReassembled()
        {
            Pair(out Kcp sender, out Kcp receiver, out Queue<byte[]> a2b, out Queue<byte[]> b2a);

            sender.SetNoDelay(1, 10, 2, true);
            receiver.SetNoDelay(1, 10, 2, true);

            // default MTU (1200) has mss > 500, so use more than one MSS
            // to actually exercise reassembly.
            byte[] payload = new byte[(int)sender.mss + 500];
            for (int i = 0; i < payload.Length; ++i)
                payload[i] = (byte)(i * 17 + 3);

            Assert.That(sender.Send(payload, 0, payload.Length), Is.EqualTo(0));

            List<byte[]> received = PumpUntilReceive(sender, receiver, a2b, b2a, payload.Length + 64);

            Assert.That(received.Count, Is.EqualTo(1));
            Assert.That(received[0], Is.EqualTo(payload));
        }
    }
}
