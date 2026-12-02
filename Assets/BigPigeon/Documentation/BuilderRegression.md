# Builder regression

PASS / starting day four creates no completed perch or paid scaffold
PASS / empty sites contain flat painted outlines only, no upright perch-like posts
PASS / UI job queries do not start or change a construction order
PASS / builder locks its first chosen site before travelling or working
PASS / one Builder order constructs one perch and charges four materials once
PASS / the completed model is parented to a fixed world site, never to a pigeon
PASS / remaining a builder for a minute does not queue the two other perches
PASS / completed builder retains its assignment and visibly waits for another order
PASS / pigeon really moves into another district during the anchoring check
PASS / moving a pigeon does not move the perch root, mesh or world bounds
PASS / both camera modes and equipment preview leave existing construction transforms untouched
PASS / nearby-site button gives an explicit new fixed assignment and activates Builder
PASS / planning while paused does not spend materials or construct instantly
PASS / a deliberate second order builds exactly one additional installation
PASS / the second order also stops without an automatic third build
PASS / assigning and building elsewhere leaves the first perch in its original location
PASS / finished sites cannot be rebuilt, moved or charged again
PASS / selecting Builder again explicitly starts a fresh single-site order
PASS / regression uses isolated save slots and preserves the player's real data

19 checks passed. Actual movement, resource costs, world transforms, camera changes and repeated explicit orders checked.
