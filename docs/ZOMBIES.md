# The dead and the car

The owner, 30 Nov 2026, after the Springfield playtest clips: "The zombies are not attacking the car sometimes. Also the
attacks are not realistic. Also the car impact with number of zombies should affect the car speed accordingly."

The clips showed three things:
- The car sat stopped in a crowd for fifteen seconds while most of the dead stood a metre or two off it.
- The ones at the car stood there playing a scream, the only attack clip the infected have.
- At 180 km/h the car went through a crowd and came out faster.

The simulation is `Core/Zombies.cs`, and the view is `Game/EntityViews.cs` and `Game/CharacterPuppet.cs`. The types
(shamblers, runners, bloaters, brutes) and what they are for are in [GDD.md](GDD.md).

## Getting at the car

- **Places round a slow car.** Under 6 m/s (`ZombieSystem.RingSpeed`) the car has places round it, a body's width
  apart: five down each side of the Stallion and two at each end. Each shambler or runner within 12 m that is coming
  for the car takes the nearest free place and walks to it. When the car is in the way, it goes round the car the
  shorter way, corner to corner, the corners standing out past the ones already there.
  - Before, they all walked at the car's middle. The first few to reach it held the rest off behind them, and those
    stood about for good.
  - In the test `ACrowdFromOneSideClosesRoundAParkedCar`, twelve of them come from one side. All twelve are at the car
    within 12 s, four of them round the far side. Before the change, five stayed standing.
- **The second rank.** When every place is taken, the rest press in behind the first rank. They reach over it and
  claw at the car, and their blows don't land. Before the Unity check of 30 Nov 2026 they swung the overhead blow
  too, into the air behind the first rank's heads.
- **The din.** While any of them is beating on the car, the rest of the crowd notices it from 1.6 times as far.
- **Grabbing a crawling car.** A car brushing past at 4 to 11 m/s gets grabbed: one try a second, at even odds at a
  crawl and one in ten near 11 m/s (`GrabSpeed`). The one that grabs it rides the bonnet, the boot or a door,
  depending on where it was. Before, a car crawling through a crowd pushed them aside like skittles.
- **Runners try again.** A runner that misses its leap tries again 1.2 s later. Before, it had one try, then ran
  beside the car and never got on.

## Beating on it

At the car, each one stands at its place facing the car and beats on it:
- A shambler about once a second, a runner every 0.75 s, a brute every 1.3 s.
- Their blows are out of step with each other, so a crowd drums on the car rather than hitting as one.
- The simulation keeps where each one is in its swing (`Zombie.AttackPhase`, from 0 just after a blow to 1 as the next
  lands), and the test `EachBlowLandsAsTheSwingComesRound` holds the blow to that moment.

The view poses the blow in code (`PuppetPose.Pound`), because the Meshy animation files have no strike in them:
- The swing: for half the time from one blow to the next, the hands are on the car, clawing and shoving. Then the arm
  comes back up and bends until the fist is by the ear, holds there a moment, and comes down hard, fastest as it lands,
  and the fist bounces off. In the first version the arm was up most of the time, and in the Unity frames a crowd at
  the car looked like it had its hands up.
- The body: the feet are planted, the body rises back as the arm goes up and leans into the blow.
- Where it stands: over a bonnet or boot it leans deep and beats down on the panel; at a door it hammers the window
  and the roof.
- Every third one, and every brute, swings both fists together. A brute brings them down onto the roof, being taller
  than the car. The rest take turns: one hand braced flat on the car while the other comes down, swapping each blow.
- A hand that holds something modelled in it is kept low: the gas station attendant's fuel nozzle (manifest
  `"holds": "right"`). Raised, the nozzle's hose stretched across the frame.

Each blow rocks the car on its springs (`VehicleView.Knock`): about half a degree for a fist and three for a brute's
slam, away from the side that was struck. A crowd sets the car rocking.

The riders got the same elbows:
- On the bonnet or boot, both hands are down on the glass ahead of the head, one beating on it while the other claws.
  At first the arms followed the body's line, and off a sloping window that rose into the air.
- At a door, the rider stands with its feet on the road and leans over the door, since the Stallion's roof is below
  its shoulders. One arm reaches over the roof and grips, and the other beats down on the window. When the car drags
  it along, its legs trail behind. At first it stood upright with both arms raised over the roof, as if surrendering.

The puppet fades over 0.2 s from whatever it was doing into its next pose or clip. Before, a body snapped from its walk
into its blows, and from its blows into its fall.

## What hitting them costs the car

- **At speed.** A body the car hits squarely is thrown at nearly the car's pace (0.92 of it). The car loses that
  body's share of its momentum:

  `body mass × 0.92 × speed ÷ car mass`

  - Body masses (`ZombieSystem.MassOf`): a shambler 75 kg, a runner 65 kg.
  - The car's crowd resistance (a car built to part crowds, or the ram plate) turns some of the loss aside: it is cut
    by 0.3 × the resistance.
  - A body clipped by the car's side as it goes by is spun aside at 0.3 of the car's pace and costs less.
  - A body goes up a metre or two, about as one hit by a car does: 2.5 to 6 m/s upward. At up to 9 m/s they went 6 to
    10 m up, over the trees.
  - A hit off centre pulls the car round a little.
  - In the test `RammingACrowdCostsSpeedByHowManyAreHit`, coasting into the dead at 180 km/h, one shambler costs the
    Stallion 5.8 km/h and ten cost 50 km/h. Before, the loss was capped and halved, so a crowd taken at 180 km/h
    cost a few km/h.
- **At a crawl.** A body the car pushes but can't throw leans back into it (`HoldOf`: 2,400 N a shambler, 1,800 a
  runner, 14,000 a brute), so a crowd against the bumper stops a slow car. In the test
  `ACarCrawlingIntoACrowdIsHeldBackAndGrabbed`, the car rolls 8.6 m into a crowd at a jog with the foot off, against
  14.3 m on an empty road.
- **Brutes and bloaters are unchanged.** A brute stops the car dead, and a bloater bursts.
- **What was already there stays.** Gore on the grille (Gum) and riders hanging on still cut acceleration and top speed.

## Seeing it in Unity

The look capture can stage a crowd at a stopped car (`Game/LookCapture.cs`, [tools/look/README.md](../tools/look/README.md)):
- `-lookCrowd 16` parks the car where the shot starts and brings 16 of the dead at it from 4 to 9 m round it. The
  car is held on the handbrake. On the brake pedal it backed away: from a standstill, the brake reverses.
- `-lookRiders 1` puts one on the bonnet, one on the boot and one at each door. They hold on about five seconds, so
  keep the settle short.
- `-lookOrbit 0,90,180,270` renders each frame from those angles round the car. 0 is behind it, and the angles go
  clockwise seen from above. `-lookOrbitDist` and `-lookOrbitHeight` set how far off and how high the camera is.

Checked in Unity on 30 Nov 2026 (Linux player, tier 1, 1434x660). The frames are on the `diag-grass-capture` branch,
in `diag/zombies1` and `diag/zombies2`.
- **The crowd:** 16 of the dead close round the parked car at every angle. The front rank leans in with its hands on
  the window grilles, the roof and the bonnet. The second rank stands behind and reaches over. The attendant keeps his
  nozzle at his hip.
- **Riders:** on the bonnet and boot they lie on the glass. At the doors they lean in over the door with their feet
  on the road.
- **Ramming:** bodies go a metre or two up. In a horde at 116 km/h, the car fell to 86 km/h over about 1.5 s.
- **Cal:** still sits right at the wheel after the elbow change.

Not yet run: on a phone, or at the High graphics tier.
