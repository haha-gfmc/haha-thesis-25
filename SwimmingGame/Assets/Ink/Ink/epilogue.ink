INCLUDE Functions.ink

VAR mcName=""

== virgin ==
-> npcStart ->
MC: Looks like it's just me and you here.
NPC: That's not true. There's others.
~pause(2)
...but it's harder to find companionship, nowadays.
MC: Yeah.
~pause(2)
MC: Do you wanna do something? We could race, or perhaps hunt for krills.
NPC: I'm leaving.
MC: Wh--what?
Not to the...
~pause(4)
But... how? Why?
NPC: I can't explain it. It just.. started to happen.
~pause(2)
MC: So you've... huh.
I didn't think.. you, of all people.
~pause(2)
MC: Well, what if.. now that you've done it...
I mean, we've never done it, you and I. Not that I've been thinking about it. But if you're leaving anyway...
~loadString("mcName")
NPC: {mcName: {mcName}. }No.
NPC: I don't-- I haven't entangled and I still never will. And I don't want to-- ugh, why would you even say that?!
MC: I.. But then... How did you evolve?
NPC: It doesn't work like that. At least, I don't think so.
NPC: It was sort of sudden. I woke up, and out of the blue there was just...
MC: The calling.
~ pause(4)
NPC: I'll miss you on the surface.
+   [I will too.]
    MC: I... I will as well.
+   [I won't.]
    MC: I won't.
    NPC: It's okay. I can do the missing for the both of us.
- ~pause(2)
MC: You're sure this isn't a...
~pause(2)
NPC: Do you think you'll be okay on your own?
~pause(2)
MC: I.. yeah, I...
~pause(2)
MC: Maybe eventually I'll join you! When I'm ready.
~pause(2)
// HAN comment: can this be more up to player's interpretation/be more vague?
NPC: I don't think the surface is for you.
MC: How can you be sure?
NPC: It's okay.
You'll be okay.
Take good care of yourself.
// virgin leaves.
-> npcEnd ->
-> END

// time passes 

// eventually, mc is outside diner. they see fish swimming around the column. it gives them an idea
// next, their organ is out, and you can entangle it around the column.
// if you do it enough, it fades out, and you're transformed again. you're an organ/fish/person hybrid. you migrate to the next world.
// eventually, there's others that join you. fade out
// coalescent || tidal rapture



