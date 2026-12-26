using System;
using System.Diagnostics;
using System.Threading;

namespace Nuomi {
    internal class ClockTests {
        static int failures;
        static void Check(string name,bool ok){
            Console.WriteLine((ok?"PASS ":"FAIL ")+name);
            if(!ok)failures++;
        }
        static void TimerPauses()
        {
            var c = new BreakClock(0, 1, 5);
            double progress = c.Progress(12789);
            c.ToggleTimer(12789);
            c.Tick(5000000, false);
            Check("Pause holds the exact deadline and progress indefinitely",
                c.State == Phase.Paused && !c.RemindersOff && c.PausedRemainingMs == 47211 &&
                c.SecondsLeft(5000000) == 48 && c.Progress(5000000) == progress);
            c.ToggleTimer(5000000);
            Check("Resume does not round to a whole second", c.Progress(5000000) == progress &&
                c.SecondsLeft(5000210) == 48 && c.SecondsLeft(5000211) == 47);
            for (int i = 0; i < 100; i++)
            {
                c.ToggleTimer(5000300 + i * 80);
                c.ToggleTimer(5000333 + i * 80);
            }
            c.Tick(5050510, false);
            Check("Rapid taps accumulate no drift", c.State == Phase.Focus && c.SecondsLeft(5050510) == 1);
            c.ToggleTimer(5050510);
            c.Sleep(5051000, true);
            c.Tick(6000000, false);
            Check("Locking hides an already paused timer", c.State == Phase.Asleep && !c.ToggleTimer(6000000));
            c.Sleep(6000000, false);
            Check("Unlock preserves the last millisecond", c.State == Phase.Paused && c.PausedRemainingMs == 1);
            c.ToggleTimer(6000000);
            c.Tick(6000001, false);
            Check("Resumed alarm fires at the original remaining deadline", c.State == Phase.Arrive && !c.ToggleTimer(6000001));

            c = new BreakClock(0, 20, 5);
            c.ToggleTimer(365123);
            c.Now(500000);
            c.Tick(501900, false);
            c.Later(502000);
            Check("Preview cannot snooze over a paused timer", c.State == Phase.Ask && !c.CanSnooze);
            c.Begin(502000);
            Check("Preview rest has an independent countdown", c.SecondsLeft(503000) == 4);
            c.Tick(507000, false);
            c.Tick(507600, false);
            c.Configure(510000, 20, 60);
            Check("Manual break and rest-length changes preserve paused focus",
                c.State == Phase.Paused && c.PausedRemainingMs == 834877 && c.Progress(510000) == 365123 / 1200000d);
            c.Configure(520000, 45, 60);
            Check("New interval is ready but stays paused", c.TimerPaused && c.SecondsLeft(9999999) == 2700 && c.Progress(9999999) == 0);
            c.ToggleTimer(550000);
            c.ToggleTimer(650000);
            c.SetRemindersOff(650010, true);
            Check("Cancellation discards the frozen countdown", c.State == Phase.Disabled && c.RemindersOff && !c.TimerPaused);
            c.ToggleTimer(790000);
            Check("Start after cancellation creates a full interval", !c.RemindersOff && c.State == Phase.Focus && c.SecondsLeft(790000) == 2700);

            c.Now(800000);
            c.Tick(801900, false);
            c.Later(802000);
            c.Tick(802600, false);
            c.ToggleTimer(902600);
            c.ToggleTimer(990000);
            Check("Five-minute snooze keeps both its deadline and fraction", c.SecondsLeft(990000) == 200 && c.Progress(990000) == 100000 / 299400d);
            c.Tick(1189400, true);
            Check("Fullscreen quiet mode has no running timer to pause", c.State == Phase.Quiet && !c.ToggleTimer(1189400));
            c.Tick(1200000, false);
            c.ToggleTimer(1230000);
            c.Tick(1400000, false);
            Check("Fullscreen grace stays halfway through its own interval", c.State == Phase.Paused && c.SecondsLeft(1400000) == 30 && c.Progress(1400000) == .5);
            var invalid = new BreakClock(0, 20, 60, false, long.MaxValue, long.MaxValue);
            var legacy = new BreakClock(0, 20, 60, true, 1234, 1200000);
            Check("Invalid or cancelled pause data never starts a frozen schedule",
                invalid.State == Phase.Focus && invalid.SecondsLeft(0) == 1200 && legacy.State == Phase.Disabled && !legacy.TimerPaused);
        }
        static int Main(string[] args) {
            TimerPauses();
            var c=new BreakClock(0,1,5);
            c.Tick(59999,false);
            Check("No early reminder",c.State==Phase.Focus);
            c.Tick(60000,false);
            Check("At one minute bring in bunny",c.State==Phase.Arrive);
            c.Tick(61900,false);
            Check("Offer appears after arrival",c.State==Phase.Ask);
            c.Begin(62000); c.Tick(66999,false);
            Check("Rest still active",c.State==Phase.Rest);
            c.Tick(67000,false);
            Check("Exit after 5 seconds",c.State==Phase.Leave);
            c.Tick(67600,false);
            Check("Back to scheduled work",c.State==Phase.Focus && c.SecondsLeft(67600)==60);
            c.Now(70000);c.Now(70900);c.Tick(71900,false);
            Check("Duplicate trigger cannot restart entrance",c.State==Phase.Ask);
            c.Later(72000);c.Tick(72600,false);
            Check("Snooze creates exactly one five minute deadline",c.State==Phase.Focus && c.SecondsLeft(72600)==300);
            c.Tick(372000,false);c.Tick(373900,false);c.Tick(388900,false);
            Check("Ignored for 15 seconds",c.State==Phase.Leave);
            c.Tick(389500,false);
            Check("Original interval after snooze",c.State==Phase.Focus && c.SecondsLeft(389500)==60);
            c.SetRemindersOff(390000,true);c.Tick(780000,false);
            Check("Cancelled reminders stay quiet",c.State==Phase.Disabled);
            c.Now(800000);c.Tick(801900,false);c.Finish(802000);c.Tick(802600,false);
            Check("Manual preview preserves cancellation",c.State==Phase.Disabled);
            c.SetRemindersOff(803000,false);
            c.Tick(863000,true);c.Tick(930000,true);
            Check("Presentation suppresses reminder",c.State==Phase.Quiet);
            c.Tick(950000,false);
            Check("One minute grace",c.State==Phase.Focus && c.SecondsLeft(950000)==60);
            c.Sleep(955000,true);c.Tick(1880000,false);
            Check("No alerts during sleep",c.State==Phase.Asleep);
            c.Sleep(1880000,false);
            Check("No catch-up on wake",c.State==Phase.Focus && c.SecondsLeft(1880000)==60);
            c.Configure(1890000,1,10);
            Check("Changing rest duration preserves focus deadline",c.SecondsLeft(1890000)==50);
            c.Configure(1891000,30,20);
            Check("New interval starts on save",c.SecondsLeft(1891000)==1800);
            var pet = new BreakClock(0,20,5);
            pet.Now(0); pet.Tick(1900,false);
            pet.Interact(16899); pet.Tick(16900,false);
            Check("Last-second touch renews idle timer, not animation",pet.State==Phase.Ask && pet.Since==1900 && pet.SecondsLeft(16900)==15);
            pet.Tick(33000,false,true); pet.Interact(34000); pet.Tick(48999,false);
            Check("Holding and release both renew idle time",pet.State==Phase.Ask);
            pet.Tick(49000,false);
            Check("Leave exactly 15 seconds after release",pet.State==Phase.Leave);
            pet.Tick(49600,false); pet.Now(50000); pet.Tick(51900,false);
            pet.Interact(52000); pet.Begin(52100); pet.Tick(57100,false);
            Check("Pre-rest affection cannot extend an untouched break",pet.State==Phase.Leave);
            pet.Tick(57700,false); pet.Now(58000); pet.Tick(59900,false); pet.Begin(60000);
            pet.Interact(63000); pet.Tick(64999,false);
            Check("Sleeping touch leaves the real rest deadline intact",pet.Since==60000 && pet.SecondsLeft(64999)==1);
            pet.Tick(65000,false);
            Check("Wake on time, keep only remaining petting grace",pet.State==Phase.Linger && pet.SecondsLeft(65000)==13);
            pet.Interact(77999); pet.Tick(78000,false);
            Check("Petting after waking also renews the stay",pet.State==Phase.Linger && pet.SecondsLeft(78000)==15);
            pet.Finish(78001); pet.Tick(78601,false);
            Check("Explicit dismissal ends the visit immediately",pet.State==Phase.Focus && pet.SecondsLeft(78601)==1200);
            if(args.Length>0 && args[0]=="live"){
                var live=new BreakClock(0,1,5);
                var sw=Stopwatch.StartNew();
                Phase previous=Phase.Focus;
                long seen=-1,start=-1;
                while(sw.ElapsedMilliseconds<75000){
                    long now=sw.ElapsedMilliseconds;
                    live.Tick(now,false);
                    if(previous!=live.State){
                        previous=live.State;Console.WriteLine("{0} ms: {1}",now,previous);
                        if(previous==Phase.Arrive)seen=now;
                        if(previous==Phase.Ask){live.Begin(now);start=now;}
                        if(previous==Phase.Leave)Check("Real rest duration",start>=0 && now-start>=5000 && now-start<5500);
                        if(previous==Phase.Focus)break;
                    }
                    Thread.Sleep(20);
                }
                Check("Live 1 minute cycle returns to focus",seen>=60000 && seen<60500 && start>=seen+1900 && live.State==Phase.Focus);
            }
            return failures;
        }
    }
}
