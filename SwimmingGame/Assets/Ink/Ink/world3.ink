INCLUDE Functions.ink

VAR coralnetAnswer=""

=== npcStart3 ===
~world=3
-> npcStart ->
->->

=== coralnetEnd ===
~pauseTutorial(false)
~ continueSinging()
~ restoreNPCsVolume()
~ restoreSwimmingVolume()
~ activateBorder("coral",false)
-> END

//GLOSSARY:
// SP3: the main love interest in this chapter, stands for "Sex Partner 3"
// beneathlings: people who refuse to entangle and evolve
// tangle preventer: chastity cage they wear to make sure the organ doesn't come out
// discurcenter: place where this chapter takes place/conference-like event 
// drought: the big event in which a bunch of merpeople migrated to the surface, and now there's only a few of them left.
// desert-ers: slur for people who left for the surface
// E-Act: entanglement

    


=== introCoralnet ===
// grindr hookup vibes, intimate talk. can we meet soon?
// happens at edge
    // vibe is horny and sad. talking to someone DL.
// it would be cool if this starts as giant textbox-less text (trailer style) and changing size & positions before fading to IRL
> so, what would you want to do if we met up?
> ahaha. that's probably not a good idea.
> why not? we don't have to entangle.
> i don't know if i could control myself around you...
> or at least..
> if you're really the way you've described yourself.
> wouldn't you like to find out?
// PAUSE
> we could also just cuddle.
> how big are you?
> do you think you could cover my whole body with your limbs all around me until i couldn't feel anything else?
> i'm pretty big.. yeah
> would you hold me so tight my ribs could crack?
> careful
> would you keep holding me, foregoing food and staying through the whole migration cycle, until our peers are back and we can act as if everything's the same?
> yes. i would like to.
> i want you to lightly brush my fins with yours.
// at this point, screen lightens. return to reality.
> what?
> is that strange?
> no.. maybe not. it just caught me off-guard.
> so?
> i would try it, if you think that's enjoyable.
> i think it's nice.
> talking to you is nice.
> i like using the coralnet again. no one really uses it anymore.
> maybe it'll come back next season? once this dircusing craze dies down.
> what if we actually did meet up?
> haha. yeah, maybe.
> seriously. why don't we meet up?
> been a while. do you still come around here? would you like to actually meet up sometime?
> i'm getting tired of the talk. let's meet up?
> sorry, i didn't mean it that way. just talking like this is really nice. you're right about the coralnet.
> would you want to meet with me sometime?
Add an answer?
+   [wanna meet up?]
    > wanna meet up still?
    ~coralnetAnswer="> wanna meet up still?"
+   [let's meet up!]
    > come on, let's meet up! i know you want to.
    ~coralnetAnswer="> come on, let's meet up! i know you want to."
+   [i want to meet you.]
    > it's getting too hard, i can't stand it anymore. i want to meet with you.
    ~coralnetAnswer="> it's getting too hard, i can't stand it anymore. i want to meet with you."
// thoughts: can i include more foreshadowing about this world & what it's like?
    // can we include a way to physically recognize the pen pal? (but obscure and could be lots of people)
    // can we see some sorta visuals in the beginning? what could it look like? but also making it lazy
- ~changeDesire("Distract yourself.")
-> END


=== welcome ===
// back inside, swimmer explores the conference. different people talk thru their various panels
NPC: Welcome back to the discurcenter! Gained any epiphany on the outside?
NPC: If you have a new theory to present, you can pick up a red badge. If you want to invite others to discurse with you, pick up a green badge. If you're just listening, pick up an orange badge.
MC: Um, I didn't see anyone wearing these?
NPC: Everything would be SO MUCH MORE ORDERLY if people did! Why don't you just try it? You can be the first one!
MC: I think I'm okay...
// talk 2:
NPC: You know, I spent a lot of time making these.
MC: Um... None of them match my colors. Sorry.
// tHOUGHTS: Maybe the badges are actually a thing that people wear?
-> END


=== pressAGuru1 ===
// conference guy presenting talking through pressing X
NPC: Harmonizing! We all love doing it, right?
It feels just "right", to sing a resonant note. Right?
But isn't harmonizing what got us into this mess in the first place? It's what leads to the E-Act!
// ISABELLE COMMENT: I wanna know more about the E act - I get a sense this character feels negatively about it.
NPC1: They're right. I never thought of it that way.
NPC2: But how will we communicate if we give up harmonizing as well? What will be left of us?
NPC: Fear not! Harmonizing is just a catalyzer. We have always been able to communicate without it!
NPC: I'm sure we can all think of a time when we were able to jump into someone else's head without any sonic exercise. Am I right?
NPC3: There was this one time...
NPC4: Yes, but how to reliably trigger it?
NPC: There is a way! Through my highly-developed psychic powers, I have found it.
All you have to do is to press "X"!
// would be funny if the tutorial that pops up says "actually, press X" if u r on keyboard. i thought it d be too corny to have the NPC say it
    // Edit, i just changed it to x
Try it! Swim up to your neighbor, and press "X"!
-> END

// the tutorial should probably say "maybe try again?" if u press X and it doesn't work.

=== pressANPC1 ===
NPC: All this time, all we had to do was press "X"!
Who could've thought it was this easy?
MC: Um, is it always that reliable for you?
NPC: What do you mean?
MC: I feel like it doesn't always work for me.
NPC: Maybe your telepathy is just underdeveloped?
-> END

=== pressANPC2 ===
NPC: Isn't this amazing? We don't have to risk entangling everytime we want to talk to each other anymore!
MC: I don't think it was that bad. You have to really do it for a while before the organs–
NPC: Maybe for you.
-> END

=== pressANPC3 ===
NPC: To be honest, I've always found singing and harmonizing really crass. I'm glad we don't have to do it anymore.
-> END

=== pressANPC4 ===
NPC: Pressing X is so intuitive! And no more having to listen to just about anyone who decides to open their mouth.
MC: But what about consent? Isn't this worse because anyone can just "press X" on you?
NPC: Have you noticed the little "X" floating above my head? If I didn't want to talk to you, I'd just make it disappear.
MC: Huh... How do I make one?
NPC: What do you mean? You've had one this whole time.
MC: What?! How do I make it disappear?
NPC: Well it's... 
It's hard to explain, it would be like explaining how to swallow.
MC: Uh... I guess maybe I'll figure it out...
NPC: Don't worry! I'm sure not that many people will want to talk to you anyway, you seem very unapproachable.
MC: ...I've been working on it.
-> END

=== pressAGuru2 ===
NPC: So what do you think? Isn't it so much more convenient?
MC: I don't know.. It doesn't always work for me.
NPC: How so?
MC: Well, I press X, but most times it's just that nothing happens.
NPC: Hmm.. Curious. You probably just need more practice.
MC: But, also, what about picking choices? Wouldn't that still require singing and potential harmonization..?
NPC: Oh, that's simple. Just use the arrow keys, then press X!
// maybe make it so this NPC can't be sung to pick choices?
    // or maybe i can just check if the player sung... but that's kinda annoying
+   [Like this?]
    NPC: Yes exactly!
+   [Am I doing it?]
    NPC: Yes!
+   [The arrow keys?]
    NPC: Yes, just like that!
- -> END

// end of optional dialogue

// to add: person presenting chastity cage
    // maybe actually better to make it different than SP3, for the sake of giving them less baggage., and make them seems  a bit less extremely outcast?
    // on the other hand could be good to establish them as inventor of things, so maybe not...
    // HAN COMMENT: I kind of like the idea that no one knows who invented the chasity cage. And they just all went along with it. I think this would make the ppl in chapter 3 look more chaotic -- like none of them knows whats going on but they just trapped here and slowly going crazy. Having an inventor that created a trend or a device that everyone uses to me sounds like a leader or mastermind. Which i think would undermine the atmosphere.

// meeting powerful psychic who controls currents
    // same as "Press X" NPC?
    
// conference person: psychologist who comes up with why people yearn for the surface (sth freudian)

=== SP3conference ===
// swimmer finds SP3 talking first mentioning the chastity cage. people respect and agree with it. then they talk about their theories about the surface, and they get booed off.
    // actually i can kind of buy the npcs buying the alien theory. what could be so outrageous that they have to kick them out?
SP3: You may know me as the inventor of the protection devices I see many of you are wearing around your necks.
For those unfamiliar, the device stops the entanglement organ from coming out, allowing us to safely collude without the threat of unwanted... "development".
NPC1: I love my tangle preventer! I was scared I had to live out as a hermit because I simply cannot get a hold of my compulsions. Even now I feel...
NPC2: I really like when my organ tries to come out and it pushes against the cage! It feels really nice, maybe even better than the E-act itself... it's okay to enjoy that, right?
SP3: Um. Anyway. I'm glad to see my invention helping so many of us.
SP3: As we all know, entanglement leads to the bodily change that makes the desert-ers yearn for the surface, which is why we all abstain.
But, my fellow beneathlings. We cannot stop at prevention! There is more work to be done!
NPC3: Yes, exactly!
NPC4: We have to do more and more and more!
NPC2: ...but what exactly, again..?
SP3: You see, the entanglement was only the first step. 
Soon, the dry and traitorous will realize that we, the wet and strong-willed, will not accept the change.
And what will they do then?
// let's break off into small discussion groups
NPC1: They will feel bad and come back!
NPC3: But then, the current will reject them and they will dissolve into foam!
NPC2: It would be nice if they came back...
SP3: If only it were that simple...
But no. The reality is...
THEY WILL EXTERMINATE US!
NPC2: Those... those desert-ers!
NPC4: But how?!
SP3: Have you ever wondered why all these changes have been taking place, in the first... place?
NPC1: I guess not really. But that's just me, not one to linger.
NPC3: I think they were born with a sick and deeply evil gene.
NPC2: One of my friends said it had to do with the planets' alignment...
SP3: Yes! Planets! Exactly!!!
The dry are.... ALIENS FROM OUTER SPACE!!!
NPC1: What?!
NPC2: I knew it. I always had a hunch.
NPC3: Well, evidently. One could infer this very easily.
SP3: They have brainwashed our brethren into changing. HOWEVER, for some unknown reason, there are those whom they cannot affect (us!).
So what will they do?
~pause(2)
They will use their nefarious alien technology to DESTROY THE REST OF US INSTEAD!!!
SP3: (If those brethren of course were even that in the first place. They could have been aliens in disguise all along. But I digress...)
    // HAN COMMENT: Maybe instead of declearing a war against ppl in the surface, SP3 propose a test on everyone in the conference to make sure there is no alien in disguise. And the test requires someone's blood or whatever, and people feel negative in doing that so they kicked sp3 out. Maybe to make the stake even higher SP3 can unwillingly do the test on one of the merpeople and kill them because the test says the subject is one of aliens.
        // hatim response:
NPC1: We– We– We can't let that happen!
NPC2: Someone has to do something!
NPC3: More than just one! Several people must do something!
NPC4: I am in complete agreement!
SP3: I'm relieved to hear this..
This is good. We should do something. And I have the tools.
I have been developing special, deadly devices, that will allow us to fight back against the surfaceans. 
These devices kill an alien instantly (I already have a working prototype), and I'm also working on a suit that will allow us to – temporarily – breathe on the surface.
~pause(2)
NPC2: That sounds SCARY.
NPC4: Would we really have to go there? Why can't you also invent automatons to do the killing for us?
NPC1: Exactly! I had the same thought!
SP3: There is no time!!
SP3: My friends, you have to be COURAGEOUS! We are facing EXTINCTION!! We need to act now.
NPC1: Speak for yourself.
NPC3: I wouldn't say I quite consider you a friend..?
SP3: It doesn't matter!! 
Do you all realize – They will kill us! All of us! We have to destroy them first!
I'm not sure if I explained this really well--
NPC3: I mean... I'm sure they'll forget all about us eventually. They probably already have!
NPC1: Yes! That's what I was thinking. Why would they worry about little old us down here?
NPC2: Of course, it would be nice to spread carnage and destruction but –
SP3: You-- you don't understand! CAN'T YOU SEE?! We have to do this now! Or else.. 
...or else... #speed: slow
~pause(2)
SP3: Oh no. Wait. You're all. I get it now.
You're all aliens! I'm surrounded by them. We're much too late. Oh no. This cannot be--
NPC3: That's a very inappropriate thing to say. I know I'm not an alien.
NPC1: I'm really not sitting well with the vibe this person is currently giving out. Can we..?
SP3: W-wait! If there's any of you -- even just a single one! Who still has control of their mind, hear me out--
NPC3: Yes, that is a good idea. Come on everyone, let's all focus our psychic energy...
NPC4: Get them out of here!
SP3: Wh– What? Wait, stop! You can't! I'm –
// SP3 is carried away by current

// Can this be broken up somehow?
// It would be nice if SP3 gives somehow evidence of the aliens
    // maybe based on the alien world from ch. 2? 
    // maybe they can antagonize enkidu, they were a chief lieutenant of sth
-> END

// the following dialogue is optional


== SP3conferenceAftermath1 ==
NPC: I noticed you didn't help us carry that shelljob away just now.
What was that about?
+   [I'm not very strong.]
    MC: I'm, um.. not very strong. Psychically.
    NPC: Aww.. I'm sure you'll get better soon!
    You really have to. You should work on it.
    MC: ...Okay.
+   [They had a point.]
    MC: Well, I don't know, maybe they had sort of a point...?
    NPC: A point... like a spike? A knife? 
    That would surprise me. Frail fish like that, I'm sure they've never been in a fight in their life. That's why they had to build odd devices.
    We're protecting them from themself, really... They wouldn't last a second up there.
    Me, otherwise..
    MC: So you're thinking of going?
    NPC: Ha! Don't make me laugh. 
    It's disgusting that you would say that.
+   [I wish I could help.]
    MC: I fully support the removal of the odd one, perhaps not physically this time. But at least emotionally.
    NPC: That's a good first step. Your emotions will make your psychic powers fiercer.
// ISABELLE COMMENT: I really like this choice, what would it be like to add a third option that's like I agree with you for supressing  SP3's speech 
- -> END

== SP3conferenceAftermath2 ==
NPC: A device capable of killing someone instantly.. What would that even look like?
MC: I don't know.
NPC: Should such technology – if it's even possible – really be unleashed in the world in the first place?
+   [It's inevitable.]
    MC: Technology is not a matter of if, it's a when. Who are we to stand in its way?
    NPC: ...Yes, maybe you're right. I'm sure we were always meant to have these tangle preventers.
    MC: It is a natural evolution because we ourselves are part of nature.
    NPC: Exactly. That individual may have wicked methods and ideas, but they served as an extension of the great current.
+   [No.]
    MC: Of course not. What if the aliens get ahold of it?!
    NPC: You mean you believe in that stuff...?
    MC: N–no, but, I mean, just like, um, a really bad person..?
    NPC: Yes. That would be very bad.
+   [We need it.]
    MC: We have to fight back against the aliens. So if it's possible, we need to make it happen.
    NPC: You mean you believe in that stuff...? Do you think I'm one too, like they were implying?
    MC: As a joke! Or like, a thought experiment. Haha.
    NPC: I don't think it's funny at all. Nor a very useful experiment.
    MC: Sorry..
- -> END
// ISABELLE COMMENT: Another good choice moment, i like how each of them gives a clear way to express a strong opinion. I wonder what it would be like if the NPC gives a different piece of lore about the aliens or the deep dark ocean that is connected to the way you answered?

== SP3conferenceAftermath3 ==
NPC: I mean, other planets, aliens who want to kill us, it's the stuff of make-believe. Right?
MC: Totally. They're sick.
NPC: It makes me think, they made the tangle preventers...
Should we even be wearing these devices knowing that they came from the same diseased mind? Why don't YOU wear one?
MC: They um, haven't made a model that fits me. My organ comes out of my...
NPC: Oh, oh, oh, please, spare me the details! It makes me light-headed..
Sick, I mean! Disgusted. Never again shall I partake in the E-act.
MC: I feel the same way.
-> END

== SP3conferenceAftermath4 ==
NPC: Dangerous ideas, that one... Do you agree with me?
MC: Sure, but... what if it's true? What if the aliens do come for us?
NPC: What if the water turned poisonous? What if my teeth disappeared? What if I woke up and my tail turned into feet?! We can't worry about every random thing!
MC: I think that last thing actually happened to someone I know..
NPC: We have each other! And that's really all matters. If the aliens do eventually appear, we'll, uh.
We'll figure something out. I'm sure.
I don't want to risk dying on the surface for that one's ideas. We don't even know whether their breathing-devices work.
MC: Totally. Yeah.
-> END

// ISABELLE COMMENT: I wonder if you can give each of these NPCs different characterization that makes it clear they are different people just from the text. When I read this I imagined all of these chunks are happening with the same character, and it could be cool to get a diversity of opinions about SP3 and to learn more about the NPCs you're talking to and the world through dialogue. Right now I'm mostly getting frantic + confused vibes from all of them.

//Drowned NPC



// just some random NPCs

== drownedNPC1 ==
-> npcStart3 ->
MC: Are you.. okay?
~pause(2)
MC: Guess not.
-> npcEnd ->
-> END

== drownedNPC2 ==
-> npcStart3 ->
MC: Are you okay?
NPC: My gills... have shrunk... I can't... breathe anymore... #speed: slow
MC: Oh-- oh no! M--maybe you should.. Maybe you should go to the surface?
NPC: What... are you... crazy? Don't... even... insinuate it... #speed: slow
-> npcEnd ->
-> END

== drownedNPC3 ==
-> npcStart3 ->
MC: Do you need help?
NPC: No... I'm sure... my gills.. will grow... back...
-> npcEnd ->
-> END

== conferenceNPC1 ==
NPC: I recognize you, from Enkidu's party. 
Didn't you go up to the surface with the rest of them?
+   [Briefly.]
    MC: Sure, briefly.
    It was unpleasant.
    NPC: Ah, I'm sure. Glad to have you back! So you didn't see any of the aliens?
    MC: Um, I didn't get a chance, no...
+   [No.]
    MC: You know, not everyone who was at Enkidu's party went to the surface, that's actually a very harmful stereotype. Weren't YOU there?
    NPC: Well, I was really just dragged by a friend, I'm not the kind that engages with that sort of things... 
    But um, yeah, me neither.
- -> END

// one of the "aliens" from world 2
== conferenceAlien1 ==
-> npcStart3 ->
{->chat1->|->chat2->}
-> npcEnd ->
-> END
= chat1
MC: Oh, you're here!
NPC: Hm? Do I know you?
MC: Oh.. No, I don't think we've met, but.. I thought everyone else like you left for the surface.
NPC: I'm sorry, "like me"? What is that supposed to mean?
MC: Ummm... I take it back, sorry. I'm not sure what I meant..
NPC: Very rude.
->->
= chat2
MC: But you're.. one of Enkidu's followers, aren't you?
NPC: What makes you say that?
MC: Just the way you.. the way you look.
NPC: And how do I look?
+   [Pretty.]
    MC: You're.. pretty.
    ~pause(2)
    NPC: Thanks I guess.
+   [Particular.]
    MC: You're.. particular. Like, I've only seen people who look like you at Enkidu's party.
    NPC: So..?
    MC: ...you're right. Nevermind.
+   [Nevermind.]
    MC: Nevermind.
- ->->

// end of optional dialogue

== redHerring0 ==
-> npcStart3 ->
NPC: Sorry cutie, I 'm trying to listen to this discurse. Could we talk later maybe?
MC: Oh, s--sure.
->npcEnd->
->END

== redHerring1 ==
-> npcStart3 ->
{->chat1->|->chat2->|->chat3->|->chat4->}
-> npcEnd ->
-> END
= chat1
NPC: Were you listening to all that?
MC: Oh, yeah. That was totally, um, crazy, right?
NPC: Oh sure. 
// PAUSE
MC: But also, makes you think, right?
NPC: Ha. You're cute. I guess so.
MC: ..!
// PAUSE
NPC: What sort of thoughts –
MC: So, have you listened to – 
NPC: What was that?
MC: Oh no, you first.
NPC: It's ok. I was just filling space. What were you saying?
MC: Ah... I was thinking, have you listened to any interesting discurse here..?
NPC: Oh, yeah. There was this person talking about coralnet and the decay of oral tradition post-Great-Drought.
MC: ...! 
So.. you're also into coralnet?
NPC: Oh yeah, haha. Sure, you could say that.
I actually just..
MC: ..Yes?
NPC: ...nevermind, haha.
MC: What is it?
NPC: Well, I found this lone coralnet somewhere around here, and I was chatting with this person... 
Anyway, it doesn't matter.
MC: Were you.. Did you sing in it, recently?
NPC: Oh yeah, just now actually. Haha.
~pause(2)
MC: Anyway, I have to get somewhere.
NPC: Sure. I'll see you around, cutie.
MC: Y–yes, I... hope so.
~ changeDesire("Return to the coralnet")
->->
=chat2
MC: So, you don't wear a tangle preventer, I noticed..
NPC: Yeah. They're cramping my style.
MC: That's cool.
~pause(2)
NPC: You also don't wear one.
MC: No.
NPC: Nice.
MC: Yes.
->->
=chat3
NPC: What are you up to?
MC: I think I was going to.. read some coralnet.
NPC: Ah. Have fun.
MC: ...
NPC: What's that look?
MC: Oh, you know. I'm going to see if anyone replied to my message.
NPC: That's cool. Good luck.
MC: ...
NPC: Alright.
->->
= chat4 
NPC: Have fun at the coralnet.
->->

// back outside, protagonist finds SP3 standing in front of the coralnet they want to use
== SP3atEdge ==
// maybe it's easy to press X with SP3, as opposed to other characters
SP3: AGH!! How did you connect with me?!
MC: I used your "X"..
SP3: My.. Ugh, how do you  get it off?!?!
MC: I haven't figured that out either..
SP3: Ok, well. What do you want?
MC: Um.. were you...
SP3: I'm sorry?
MC: Do you... No... It can't be.
SP3: WHAT?!
MC: Were you using that coralnet just now?! #speed:fast
~pause(2)
SP3: What? No.
No one uses those anymore. Besides, that's outdated technology.
~pause(2)
SP3: Oh, I see. I'll get out of your way.
MC: Thanks.
Um.. Actually, by the way..
SP3: Yes?
MC: About what you were saying at discurcenter.. About the aliens and how they're going to kill us...
+   [Do you believe it?]
    MC: Do you really think the aliens will come and kill us all?
    SP3: You have to be really stupid to NOT see how obvious that is.
    MC: ...
    That's a mean thing to say.
    SP3: Well, it's reality. I hope one day – soon – you will all wake up to it.
+   [Is it serious?]
    MC: Is it really that serious?
    SP3: You have to be really stupid to NOT see how obvious that is.
    MC: ...
    That's a mean thing to say.
    SP3: Well, it's reality. I hope one day – soon – you will all wake up to it.
+   [Are you okay?]
    MC: Or actually.. are you okay? They handled you pretty roughly back there.
    SP3: It doesn't matter. That was a mere setback.
- MC: But... do you really think everyone back there were aliens as well?
SP3: Perhaps I overreacted after being ridiculed. But probably at least some of them...
SP3: Oh, and, I recognize you now.. You're that one with.. the deformation?
MC: Your tangle preventer doesn't fit my physionomy, yes.
SP3: And I apologize for that, truly. 
I will work on a prototype for you soon, very soon, as soon as I can find the time, but... the mission comes first.
MC: Oh. Okay. 
+   [Thanks.]
    MC: Thanks, that's a relief.
    SP3: You're welcome.
    
+   [Take your time.]
    MC: Take your time. I understand the seriousness of the situation.
    SP3: Thanks.
- ~pause(2)
SP3: Anyway, can you close your eyes while I leave?
MC: ...? Sure?
// closing eyes animation, SP3 DISAPPEARS, open eyes
-> npcEnd ->
-> END

VAR coralnetAnswer2=""

== coralnet2 == 
{coralnetAnswer}
> sure, yeah. sorry i wasn't checking these for a bit. meet me at the discurcenter.
> i think you'll recognize me.
// MEET at a specific place? can't think where exactly rn
{
- coralnetAnswer2=="":
    Add an answer?
    ->answers->
- else:
    {coralnetAnswer2}
}
-> coralnetEnd ->
-> END
= answers
+   [Okay!]
    ~coralnetAnswer2="> okay! i'm excited to see you there!"
        
+   [Sure.]
    ~coralnetAnswer2="> sure, whatever. i may be around."
+   [I'll be there!]
    ~coralnetAnswer2="> i'll be there!!!! on my way now!!"
- {coralnetAnswer2}
->->

    
// back at conference

// what if:
    // it would be cool if the discurcenter is totally different after u come back, like maybe ppl are fighting or something
    // Coralnet crush gets them on a wild goose chase like "go to card center" and the person there is like "oh u just missed someone, go at this other place"

// MC goes to meeting place but no one is there



// MC meets red herring again but it's obvious it was never them
    // at this point, we're kinda setting up "ooh it was always SP3..." classic romcom trope, but i think it's interesting that we just never find out who (or maybe there's a totally random generic NPC who implies it's them and MC doesn't catch on it)
    
== redHerring2 ==
-> npcStart3->
{->chat1->|{&->chat2->|->chat3->|->chat4->}}
-> npcEnd ->
-> END
= chat1
NPC: What's going on, cutie?
MC: N–nothing much..
NPC: You seem nervous.
MC: Oh, really? Um, I wasn't trying to be, haha.
MC: It's just, I haven't done this in a while..
NPC: Right.
MC: But I'm glad we're meeting.
NPC: Sure.
~ pause(2)
MC: So, would you like to go go elsewhere..?
NPC: What for?
MC: Oh, just, uuuuh, we could also just talk here! That's fine as well.
NPC: As opposed to..?
MC: W–well, you know, what we talked about, on the coralnet..
NPC: Oh, that was you?
MC: Yeah... Wasn't it.. obvious?
~pause(2)
MC: Are you disappointed?
NPC: Oh no, sorry. Um, sure, I mean, we could talk more I guess...
...But I usually prefer to keep those sort of things on the coralnet. 
Preserves the anonymity and everything. It's kind of the idea of the whole thing, actually.
MC: But... didn't we say we would.. meet up?
NPC: Huh? I don't think so.
~pause(2)
NPC: Maybe it was someone else? You never know with these sort of things.
MC: R–right.......
NPC: You're the person... who was talking about recreational suffocation, right?
MC: What?
~pause(2)
MC: I'm going to go now.
~changeDesire("Go back outside.")
->->
= chat2
MC: Sorry, you were talking about..
NPC: Recreational suffocation?
NPC: You know, holding your body up on the surface until you can't take it anymore. For physical pleasure.
MC: You go back and forth?!
NPC: Well, you know, if you don't entangle it's perfectly safe.
You can stay right on the edge. And the pleasure is something.. totally different.
MC: I, uh, no, I don't, I don't think that was...
MC: That wasn't me.
~pause(2)
MC: I should probably –
NPC: Were you trying to entangle with me? Is that what's going on?
MC: Well, no... I thought it was.. nevermind.
~pause(2)
MC: But, since you ask..
+   [Would you be interested?]
    MC: Would you.. be interested?
    NPC: Huh? No, I just told you. I don't engage. I'm no desert-er.
    I go up there for fun now and then, but I don't actually want to change. That would be sick. In a negative way.
    ~pause(2)
    Sorry. I don't mean to judge.
    MC: ...
    NPC: I hope you can find whoever you were talking to.
+   [Nevermind.]
    MC: Nevermind, it was just a misunderstanding. I apologize.
    NPC: It's alright. No worries.
    // pause
    NPC: Well I hope you find.. whoever you were actually looking for.
    MC: Um, yeah. Okay.
- ->->
= chat3
MC: What if...
Maybe I could try this recreational.. suffocation?
NPC: You seemed pretty grossed out just now.
MC: Sorry. I was just.. taken aback.
NPC: Okay.
I don't know if you could take it.
+   [We could do it together.]
    MC: Maybe we could.. try it together.
    NPC: Uuh, no offense but. I think you kind of ruined the vibe.
    MC: Oh.
    ++   [But you called me cute?]
        MC: But you called me cute earlier..?
        NPC: yyyyeah, sure. I did. But that doesn't really mean much.
        Don't take it personally.
        MC: ...sorry for making it weird.
    ++  [Okay.]
        MC: Okay.
+   [I've done it before.]
    NPC: Oh, really?
    MC: But.. it didn't feel that good.
    ~pause(2)
    NPC: Sorry to hear that.
+   [You're right.]
    MC: Yeah. You're probably right.
- ->->
= chat4
NPC: So, were you able to find your coralnet person?
MC: No. I think maybe I was just being pranked..
NPC: That would be awful. I'm sorry if that's the case.
~pause(2)
MC: I think I'll go check back anyway, maybe they left another message.
NPC: Sure, yeah, that's possible. Good luck.
->->
    
// time passes?

// MC is back outside, wants to try communicating thru coralnet again

// they see an entrance to SP3's hideout.

// in there they see the crazy weapons

== SP3hideout1 ==
// HATIM THOUGHTS: i feel like SP3's conspiracies are too general... it'd be better if somehow they were more specific/funny
// HAN THOUGHTS: what if sp3 is setting up a trap here so no intruders can come in but mc accidentally ruined it. Or something along the line so that there is a power dynamic between the 2 to make mc feel more sorry than angry at sp3 claiming a space. It could also make the atmosphere a bit more vulnerable.
SP3: Aha! You've fallen right into my trap!!
MC: What? Let me go! What is going on?
SP3: Devious alien! You will not ruin my plans!
~pause(2)
SP3: Oh, it's you.
MC: Let me go! I'm not an alien!
SP3: Oh yes? Let's see what this test I have developed says!
MC: You made a test..?
~pause(2)
SP3: Huh. Negative.
MC: Of course! Now untie me!
// fade out, MC is untied
SP3: Okay. Leave now.
MC: But.. wait, what is this place?
SP3: It's my spot. Now leave.
MC: "Your" spot? 
What makes it yours? And how do you enforce such a rule?
SP3: AGHH! Just get out! Sorry about the trap but now I have to get back to work!
MC: But... Now that I'm here, I kind of want to..
// SP3: AGHH! Stop using my X!! 
// And.. WHAT ARE YOU DOING HERE?!
// MC: I just wandered in.. what is this place?
// SP3: It's none of your business! Get out of here!!
// MC: What? I'm free to be wherever I want to be.
// SP3: This is MY spot! You can't be here!
// MC: "Your" spot? 
// What makes it yours? And how do you enforce such a rule?
// SP3: AGHHHH Just get out!!!
// // ISABELLE COMMENT: Intense genius can be super cool to play with, have you thought of any of your favorite intense genius archetypes? Maybe you could study those for inspo on the alien theories so you can make them more specific. 
// MC: Look, I just came in here out of curiosity. I'll leave you alone if you want but now I want to...

+   [Learn about the aliens.]
    MC: Can you tell me more about the aliens?
    SP3: ...Really?
    You're not making fun of me?
    MC: Seriously! It seems.. exactly that, serious. I want to learn more.
    SP3: Okay...
+   [Hang out.]
    MC: What if we hang out together?
    SP3: Hang out?
    With... me?
    MC: Sure.
    SP3: Why?
    MC: I don't know. We're both sort of outcasts?
    SP3: The only reason I've been outcasted is because of my ideas! It wasn't always like this... but they know I'm right!! 
    SP3: But... they're too cowardly. I don't know what to do anymore.
    ++  [It wasn't like this?]
        MC: It wasn't always like this?
        SP3: No! Everyone loved it when I made them those tangle-preventers. Not that I ever got anything good in return.
        But no actually wants to raise a flipper. 
        As soon as I started talking about actually doing something about it, I'm "crazy" and I have "dangerous ideas".
        SP3: And now, for someone like you to pity me... I can't take it!
        MC: ...
        SP3: But look, maybe.. Maybe I can make you understand, at least.
    ++  [Tell me more.]
        MC: Maybe you can tell me more about.. all this stuff?
        SP3: I guess.. that change starts somewhere. Even if it's someone like you. 
        Very well then. You'll be my first adherent.
        MC: ...
+   [Entangle.]
    MC: I'm just looking for someone to entangle with.
    SP3: Are you.. you're kidding me?!
    You realize, we're about to GO INTO WAR. And you're thinking about entanglement? To try and join the enemy camp?!?!
    MC: Look, it's not that serious. I've done it more than once and I even tried going to the surface, too, and nothing happened.
    SP3: You did... WHAT?!
    Nothing happened, for now!!
    And even if you were "immune", just because it didn't do anything for you, it doesn't make me safe from the change!
    MC: Ok, fine, whatever. 
    SP3: IT'S NOT WHATEVER!!!
    SP3: For crying out loud, this is the most serious and important thing going on right now! If you don't get that...
    I'll make you understand. Look around you. Do you think this is a joke?!
    MC: It kind of looks like it.
    SP3: It's not. I'll explain everything to you. And then we'll see if you'll still want to entangle.
    MC: .....Okay, fine.
- //SP3 moves around the room to show you stuff
SP3: Okay. Look at this. 
It's a fragment of the ancient temple where Enkidu's parties go on.
I'm sure you've noticed this, but the way the rock (if it even is rock) is built, the intricacy, so angular, the precision, the tiny indents...
We don't have any technology to build such structures! If this was made by our ancestors, how could we have lost such useful knowledge?
Simple. It must have been an alien civilization.
// ISABELLE COMMENT: I see what you mean about your note feeling like it isn't that specific. I have a bunch of questions: What makes archetecture feel alien? What kind of evidence would you want to see to believe aliens exist? What does it mean if you entangle with an alien? What does it mean to SP3 to entangle? 
SP3: And if you look closely, you can even see depictions of people entangling.
MC: Huh? I don't see it.
SP3: It's stylized. You just have to look closely.
~pause(2)
Enkidu, of course, led everyone up to the surface during the Great Drought. From the temple of the civilization that we know nothing about and with the depictions of entanglement.
// HAN COMMENT: a thing could be sp3 discovered the temple rocks are making a sound that mesmerize people and that is what enkidu uses to convert everyone in the party. And the sound could be the club music in chapter 2 haha.
// HAN COMMENT: mc could say something like "I was there!" and shares a bit of their lore as well.

// ISABELLE COMMENT: If you were the MC, what kind of questions would you ask SP3? What questions would you have about the aliens? What would it mean if this scene was a little more vulnerable + tender and the MC got to ask questions rather than just answering them?
Do you think that's a coincidence?!
+   [Probably.]
    MC: Yeah..?
    MC: And I still don't see the shapes.
    SP3: No matter. There is more. You'll see.
+   [No.]
    MC: You make a point...
    MC: Now that I think about it, there were also those music-emitting rocks.. And no one even knew how they worked.
    Maybe they... hypnotized everyone, with that other-worldly music! That must be it!
    SP3: EXACTLY!
    SP3: I'm glad to hear that. Now, come this way.
- SP3: I found this broken bottle floating around while migrating. Inside, there was this flimsy material with squiggly symbols.
Take a look. Complete nonsense, right? At first. But I analyzed it further...
...and I realized that the symbols repeat, but in different configurations. Kind of like words and sentences. 
In other words, this is a method of transmitting knowledge. A language! 
Like coralnet, but you can see it all at once. And it doesn't decay in the same way.
Now, do you understand how revolutionary that is? 
If someone from our civilization has come up with it, first of all, could they even? And secondly, why wouldn't we already have adopted it?!
What do you think?
+   [Ridiculous.]
    MC: I've met lots of very creative people. They could come up with this.
    I also don't really see what makes it better than coralnet. And besides...
    ...you still haven't said anything that proves that these people are from "outer space", and not just the surface.
+   [Huh...]
    MC: That really blows my mind. I don't know what to say.
    Well, actually, there is one thing...
    I mean, all this makes sense, but how do you know they're from outer space? Why couldn't they just be...
    ...people, but from the surface?
- SP3: Ok, first of all, people do not breathe air. That's simply not possible. We need water for proper brain development.
These "people" must have totally foreign – alien – biology.
MC: Okay...
SP3: And now, take a look a this.
// shows you the rocket launcher
// ISABELLE COMMENT: obsessed with rocket launcher just being there
SP3: Do you have any idea what this might be?
MC: ...No.
SP3: Look inside. Do you see the way the inside is molded, perfectly shaped to host two persons next to each other in a seating position?
MC: What about this.. person? Is this an alien?
NPC: Pay them no mind. Now check this out.
// SP3 turns on the propulsion engine. It spouts out fire 
MC: Wow! What is that?
SP3: After some tinkering, I've come to understand it's some sort of mechanism that propels the machine forward at very high speeds. 
So, it's a machine that hosts up to 2 people, for the sake of prompt long-distance traveling. In other words...
+   [Interstellar travel.]
    MC: ...interstellar travel.
    SP3: Exactly.
    MC: Wow. This is insane, and I am now truly convinced. We have to show everyone!
    SP3: Don't make fun of me.
    MC: I'm not.
    SP3: ...Are you?
    MC: I still have a lingering question though: what makes you think they're will try to kill us all?
+   [I don't know?]
    MC: I don't know..? I don't see what this proves besides the fact that people on the surface have different technology. 
    SP3: It's obviously what a space-faring civilization would've needed to build!
    MC: But... what if they just wanted to go sort of far away in a short amount of time?
    SP3: They could've "walked".
    ~pause(2)
    MC: I guess so.
    SP3: That's what they do on the surface.
    MC: Right.
    ~pause(2)
    MC: ...Anyway. Whether they're "aliens" or just people from the surface, it doesn't really matter. 
    SP3: Yes it does! And they are aliens!
    MC: Okay. Regardless, the more important question is: how do you know they're going to try to kill us?
- SP3: That part is easy. 
At this point, especially after the Great Drought (without even accounting for pre-existing aliens), their numbers surpass ours.
So they are stronger, so they will kill us. It's the law of nature.
MC: But... most of these people, they were our friends. They wouldn't just kill us, just.. just like that.
SP3: Think about it: would our "friends" have abandoned us, while in possession of their full mental capacities? 
Of course not! 
They're obviously brainwashed. So whether or not they "would" do it doesn't matter. They're not in charge anymore.
~pause(2)
MC: The people at Enkidu's party didn't seem brainwashed.
SP3: Really?
+   [Really.]
    MC: Really. They seemed genuine. 
    They were excited about going up there, they craved new experiences, they...
    SP3: But why? Where does the "craving" come from, without knowing what's waiting for them up there?
    MC: I don't know.
    SP3: Isn't it more realistic that some outsider entity PLACED the craving inside of them?
    MC: ...Maybe?
+   [No.]
    MC: No, you're right. 
    They were acting as if they were in a trance. Like.. something, or somebody was controlling them.
    They were in complete bliss. It didn't make sense. As if the idea of going to the surface was totally natural.
    SP3: Exactly. That sort of difference cannot be bridged.
- SP3: And of course... there IS the possibility that they will not attack. That they will leave us in peace.
But that's not a change I'm willing to take. And what if we develop a way to turn them back? That would be a threat to their civilization.
So we have to make the first move.
// ISABELLE COMMENT: I wonder what it would be like if SP3 has a kind of test for deciding who they can trust, and as a player you can fail it and get less info about the world, or pass it and be rewarded with SP3's grand plan?
// HAN COMMENT: again here maybe if we go with the sp3 testing idea sp3 could test mc and confirm they are not an alien. And mc could be the first person that yield a negative result. And this could be lore accurate because in the end mc is the only person that cannot evolve. And maybe sp3's biggest secrect is they are also tested positive...
// pause.
Any thoughts?
+   [You're crazy.]
    MC: You're fully insane. You need some sort of help.
    MC: And what about these "weapons"? I haven't seen any of them?
+   [I'm convinced.]
    MC: The truth now clearly appears to me. I will take up arms with you.
    MC: Speaking of, what about those weapons you've been developing?
+   [I'm in-between.]
    MC: I would say I'm neither fully convinced nor in total disagreement. I would need one more thing to nudge me a particular way.
    MC: Now, I'm remembering you talking about weapons. Can I see those? Maybe that will be the deciding point.
- SP3: They're all around you! Also, what I have strapped on my person currently.
MC: And how do they work?
SP3: It's very simple. I press this trigger right here...
... and tiny projectiles fly over to the enemy, piercing and causing irreparable bodily harm. It's the same principle as the propulsion device. 
MC: Huh. So you've been using their technology.
SP3: We must! It doesn't please me of course, but we cannot let ourselves be surpassed! We must level the field!
MC: And the propulsion device..
SP3: Ah, you've noticed! 
It's pointed straight towards the surface. When I have mobilized the masses, we will use it to rapidly launch and take them by surprise!
MC: This.. goes straight to the surface?
// camera shifts towards the tunnel upwards and things get kinda blurry/mystical
SP3: Yes! But this world is very deep under, it would take almost a full season just swimming up there. Hence the launcher.
MC: Huh...
// earthquake starts to happen
SP3: That's not good.
MC: What is going on?!
SP3: This happens sometimes. We should, um, leave. In case of a cave-in.
// HAN COMMENT: again if we go with the trap idea the trap failing could be mentioned here. Like sp3 would say the trap are meant for this kind of situations.
// the exit has been caved in
SP3: ...I'm not strong enough to move this. Can you help?
MC: I.. I'm also not very good with telekinesis.
SP3: That's a problem. Well, we can go into the other room. It should be sturdier.
// SP3 moves a tiny rock, opening the path to the archives
SP3: Okay. Follow me!
-> END

// TO-DO: If we're going with trap idea, then maybe SP3 doesn't untie MC until  right before the earthquake.
// or maybe in the middle/after the first showing off something. i want it to feel like MC wants to be there, at some point
// maybe each time u can decide whether to remain tied up? lol

== SP3archives1 ==
// SP3 seals the entrance
MC: ..Is this really much better?
SP3: Well, the last time this happened, there weren't any rocks falling down here.
~pause(2)
// there's a few rocks that fall
SP3: Those are just pebbles.
MC: ...
~pause(2)
// the earthquake is less loud
MC: And this phenomenon... It has been happening a lot recently?
SP3: Yes, more frequently. One wonders...
MC: You think...
SP3: OF COURSE! IT'S THE ALIENS! THEY'RE ALREADY ATTACKING US!
MC: Oh no...
SP3: GAH! We must exit at once and inform everyone! We must launch ASAP!
MC: Maybe we should wait for the shaking to stop..
SP3: Right.
~ pause(4)
MC: So.. this room...
SP3: Pay it no mind.
MC: Huh? Why not?
SP3: It's just a silly project of mine. Nothing to do with the mission.
MC: It looks.. interesting. I'm curious about it.
~pause(2)
MC: It's not like we have much else to do. Unless you want to...
SP3: AGH!! No! I know what you're about to say.
MC: Do you?
SP3: Yes. And I want no part in that. Fine. I'll tell you. 
~pause(2)
I've been archiving.
MC: Archiving?
SP3: Yes. 
So far, the way we, people of the sea, have kept our history has been solely through oral memory. 
There's the coralnet of course, but its memory is limited and they, too, die.
So... when we die, our memories die with us. And now, with so many of us gone, a lot of has already been permanently lost.
MC: Why is that a problem? We've been doing fine so far.
SP3: Well, look at the aliens, for example. How could they come up with such advanced technology? A single person over a single lifetime couldn't have come up with all of it.
It's the "language" system I showed you earlier.
Can you imagine? It must have allowed them to transmit information between people 10, 20 generations apart! Who were never alive at the same time! 
If they could build upon each others' knowledge, no wonder they came up with such wonderful technology!
// ISABELLE COMMENT: a beautiful way of looking at archives
MC: Wonderful..?
SP3: I mean, DEMONIC! But also, highly sophisticated. I must admit. And, I mean, also...
MC: Yes?
SP3: I think.. it's also perhaps not an awfully terrible idea to have some sort of way to remember those who left us...
...even after they've been brainwashed, even after we ourselves are gone.
MC: So, this room..?
SP3: Simply speaking, I took inspiration from the aliens' symbols, and I came up with a system to record information...
... which I used to transcribe everything I could about different brethren we've lost to the surface.
MC: Ah...
SP3: I can... transmit the knowledge, so that you know how to read it.
// telepathy
~ pause(2)
SP3: There you go. Now try going up to a transcription and pressing "X".
// at some point during the convo the earthquake subsides
-> END

// MC reads some obituaries

// you can talk about individual people?
    // maybe unnecessary, maybe u can just see and notice
    // one of them is the Ex
  
VAR talkedAboutEntanglementPositively=false
VAR mcName=""

== SP3archives2 ==
->npcStart3->
MC: So...
You gave them names.
SP3: ...Yes. Another alien invention.
I'm ashamed to admit it, but it is useful. Much more practical way to refer to a specific person -- and remember them by -- than "that one".
MC: I..
~loadString("mcName")
{ 
- mcName!="":
    ->nameAside->
-else:
    MC: It makes sense. I think.
    SP3: Yes...
}
- ~pause(2)
MC: But this.. transcription.
SP3: What about it?
MC: I can see it's useful. But it also feels sort of.. hollow, or cold.
MC: It's odd, to feel the words and the meaning, but without a voice.
SP3: It is a different feeling, yes.
~ pause(2)
MC: I feel...
SP3: Yes, me too.
MC: But... we shouldn't.
SP3: No.
~pause(2)
MC: Do you think it's always bad?
SP3: Well, certainly there are instances of those who have engaged in it and not further transformed, but there are really too many unknown factors to do it safely.
~pause(2)
SP3: I think.
MC: So you've never --
SP3: I have.
But I'm sure that someone like you --
MC: What does that mean?
SP3: What?
MC: I don't know. "Someone like you". You keep saying that. 
What is it about me? Do you think I'm beneath you or something?
SP3: N–no.. I just mean.. someone.. more experienced.
MC: Oh. I see.
SP3: Which.. doesn't necessarily mean that I judge you for having engaged, in the past.
I don't.
~pause(2)
SP3: I'm sure you've done lots of things I wouldn't even... I couldn't even imagine.
~pause(2)
MC: So... There is this thing..
SP3: Yes?
MC: I've done it a few times, and it's not really entanglement...
But it feels nice. In a way... it's even better?
~pause(2)
Maybe we can try it together? It doesn't have to be anything else. Just some.. cuddling. 
SP3: Do you really...
MC: No organs. And you can keep your tangle preventer on.
SP3: Okay... Alright. Let's try it then.
I'm curious.
MC: Okay.
-> npcEnd ->
-> END
= nameAside
+   [...also have a name.]
    MC: I also have a name.
    SP3: Oh?
    MC: It's...
    MC: "{mcName}".
    SP3: Why do you.. or how did you decide to get one?
    // HAN COMMENT: its more natural to me if sp3 is surprised and ask why here
    MC: I don't know. It was Enkidu's idea. 
    They said they liked to hear others say it.
    SP3: {mcName}.
    Is that nice?
    ++  [Yes.]
        MC: ...Yes. But.. I haven't used it since the Great Drought.
    ++  [No.]
        MC: Um.. Maybe it still doesn't fully feel like "me".
        MC: But I haven't used it since the Great Drought.
    ++  [Unsure.]
        MC: I'm.. not sure. It's kind of weird to hear it again.
        MC: I haven't used it since the Great Drought.
    -- SP3: I think.. it is nice. {mcName}.
    MC: Thanks.
    SP3: I think it's okay to have one. And it's useful. Not everything from the surface is necessarily... contaminated.
    MC: Yes. Maybe. 
    Do you have one?
    SP3: I haven't come up with one but... I'm thinking about it.
    // HAN COMMENT: what if mc comes up with sp3's name here, using the same system
    ~pause(2)
    MC: What if..
    ++  [I name you?]
        MC: What if I gave you one?
        ~pause(2)
        NPC: No thank you. I would rather wait to come up with one myself.
        MC: Oh, okay. No worries.
    ++  [Nevermind.]
        MC: Nevermind.
+   [...think that's nice.]
    MC: It makes sense. I think.
    SP3: Yes...
    // pause
-->->

== SP3cuddle ==
// MC and SP3 are touching each other at the same time
MC: Does this feel okay?
SP3: Yes.
SP3: What about you?
MC: It's good
// pause 
SP3: It's strange.. this feeling.
MC: What feeling?
SP3: This was actually.. the first time I've been able to share my work without being made fun of.
Well. You did make fun of me.
MC: I'm sorry...
SP3: ...
SP3: Still, it feels comforting, even if I'm not entirely sure about your intentions.
...Ah! My speech is.. less inhibited than usual. How odd. Is this a byproduct of this.. cuddling?
MC: I... I don't know. I've never thought of it that way.
Do you need to stop..?
SP3: No.
MC: Okay.
~pause(2)
MC: Well, for what it's worth, I do think...
+   [Your work matters.]
    MC: Maybe people don't see it now, but what you're doing really matters.
    I think it's important to keep the memory of those who are gone alive. 
    SP3: ...
    It's comforting to hear someone recognize that.
    Do you have any sort of thing like that? Something that you do that feels... important?
    ~pause(2)
    MC: I-- I don't know. It's been kind of.. weird...
+   [It's okay to care.]
    MC: It's okay to have something that you care about so much, that cannot be.. contained.
    I think... 
    I think I know what that's like.
    SP3: How so?
+   [We're the same.]
    MC: I think you and I are similar.
    We're both... against current. So I think you're not the only one feeling this way.
    SP3: How are you against current?
    MC: ...
- MC: There was... this person.
MC: That I really cared about... We really.. or.. I think I really loved them.
MC: Whatever.. haha. Whatever that means.
SP3: What's funny?
MC: I don't know.
Anyway. They left for the surface. And it's felt like I haven't really been able to care about anything else, since.
And it's been so many cycles. And I just can't get them out my mind.
SP3: I think that's different.
MC: What?
SP3: I'm doing all this for the survival of our species. You're speaking of a lover spurn.
// MC removes hand
MC: ...
SP3: You're pathetic.
MC: .....
+   [You're pathetic.]
    MC: You're the one who's pathetic. Hiding away here in your tiny hole.
    MC: I think you know, deep inside your heart, that none of this seahorseshit is true.
    I think you just want an excuse to feel superior over everyone else.
    SP3: That's not true.
    This matters. It's real. IT'S REAL!!
    ~pause(2)
    MC: I didn't mean to -- #speed:fast #ambient #time:0.5
    SP3: I'm sorry for calling you pathetic. # time:2 # notambient
    If you still wish to do so, you can tell me more about your.. ex-lover.
    MC: I don't... I don't want to talk about them anymore.
    I feel like they're all that's been on my mind, lately, so I.. well... actually..
    Them, and the entanglement.
+   [Fuck you.]
    MC: Fuck you. I wasn't..
    Of course I'm not saying we're the exact same. 
    I was just trying to relate to your feelings and open up as well. You don't have to be so fucking dismissive about it.
    You're not better than me just because.. 
    ~pause(4)
    SP3: I apologize.
    If you still wish to do so, you can tell me more about your.. ex-lover. I didn't mean to... be so abrasive.
    MC: I don't... I don't want to talk about them anymore.
    MC: I feel like they're all that's been on my mind, lately, so I.. well... actually.. 
    Them, and the entanglement.
+   [You're right.]
    MC: You're right. I really am. I...
    I don't know how to... how.. how to NOT BE LIKE THIS ANYMORE!!!
    MC: IT SUCKS!!!!
    ~pause(2)
    SP3: Have you...
    Have you tried anything doing anything to... stop feeling this way?
    MC: The entanglement.
    SP3: Right.
- MC: To be honest, I..
I really miss it.
SP3: ...
MC: Which, I know it's bad, but it just felt.. so.. so...
~pause(4)
// HAN COMMENT: What if there is less complete scentence and more "..." back and forth
SP3: Did it make things better for you, though?
+   [Yes.]
    MC: It.. helped.
    At least, when I did it, I didn't think of them.
    ~pause(2)
    For some of it, at least.
    But those moments were still good. Better than anything else.
    ~ talkedAboutEntanglementPositively=true
+   [No.]
    MC: It made things worse. 
    Now I just have a second subject of obsession.
    And doing it with others just made me lonelier.
+   [I don't know.]
    MC: I don't know. Maybe. Maybe not.
    In some ways I wish I never even found out about it.
- SP3: What about.. have you tried meeting other people? In contexts outside of entanglement?
MC: I.. I have, and there were some nice people, but..
I feel like.. the entanglement, it kind of... it ends up happening, and then it makes things feel weird and then..
I don't know. I can't help myself. Or maybe.. maybe I can no longer connect with other people.
~pause(2)
SP3: I also feel that way.
~pause(2)
Still, I'm somewhat jealous.
MC: What do you mean?
{ talkedAboutEntanglementPositively:
    SP3: I only really entangled a couple times. And it wasn't.. as good as you described it.
    SP3: But now we both know the truth about it.
- else:
    SP3: I only really entangled a couple times. At least, you got to enjoy it a few more times, before..
    SP3: Well. Now we both know the truth about it.
}
MC: Right.
~pause(2)
SP3: Can I show you something?
MC: Sure.
// SP3's bra slips off, revealing nipples
MC: ..how long have you had these?
SP3: A few seasons. 
MC: What are they, anyway?
SP3: I'm not entirely sure. But I've seen others grow these. And soon enough...
...they would move to the surface.
~pause(2)
I.. I feel silly. I'm always advocating to fight back against the aliens, but I may be the most.. compromised of us all.
The test I gave you, earlier? I tried it on myself. And I.. I...
~pause(2)
It's not infallible, anyway. I have to work on it further. It's difficult to know if it works without a control group. But still...
I worry.
~pause(2)
MC: I think..
+   [Change is ok.]
    MC: I think maybe, maybe it's just a proof that you're changing, and... it doesn't have to be bad?
    MC: Change always happens, one way or another. It doesn't necessarily mean you're meant for the surface.
    Do you... feel the craving?
    SP3: No. I.. don't think so. But...
    SP3: I don't know.
    MC: Well, maybe you just have to believe that you don't, nevertheless. Otherwise..
    SP3: ...
+   [It looks good.]
    MC: I think it kind of looks nice on you.
    SP3: What?
    MC: It's cute.
    SP3: Do you really think so?
+   [Maybe it'll stop.]
    MC: Maybe it'll just stop there.
    SP3: ...
    MC: I mean, we still don't know anything about it, right? And you said it's been a few seasons, already.
    MC: Maybe it'll even fall off, eventually! Maybe you just have to continue being careful and.. continue not engaging.. in..
- ~pause(2)
MC: Wait, do you hear that?
-> END

== SP3afterCuddle ==
-> npcStart3 ->
MC: It sounds like..
~pause(2)
MC: They shouldn't be doing it.
SP3: Yet they do.
MC: I'm... kind of surprised.
SP3: You know... that everyone still does it, right? 
I may be an outcast, but I'm not that oblivious. It always happens right outside my cave, too.
MC: ...huh.
I really thought..
What about the tangle preventers? Most people wear those.
SP3: It makes them feel safe, I suppose.
~pause(2)
SP3: But it's not difficult to take off. You just have to..
~pause(2)
MC: We've been here a while.
SP3: We should wait for them to finish. Before coming out.
It would be awkward otherwise.
~pause(2)
SP3: It really sounds..
MC: It's beautiful.
SP3: Yes.
~pause(4)
// they move towards each other
MC: We shouldn't --
// SP3's preventer comes off
-> npcEnd ->
-> END

// main act happens

// climax
    
// harmonize to talk, SP3 responds
== SP3postEntanglement ==
-> npcStart3 ->
MC: So.. maybe we can.. do this again sometime.
Or maybe not.
~pause(2)
But I'm starting to think, maybe it's not necessarily always bad to entangle. This time, it actually kind of felt...
I don't know, haha. Right? I'm just thinking out loud.
~pause(2)
MC: ...What's wrong?
SP3: I-- m--.... po---- 
MC: What?
SP3: O-- - -- ------e -e-----
MC: I don't receive you very well.. Is everything okay?
~pause(2)
// an earthquake starts, much more fierce than the last
MC: Ah!
-> npcEnd ->
-> END

// MC folds in on themselves,
// screen fades OUT
// screen fades back in, rubble everywhere, entrance is destroyed,

// MC comes out to see SP3 looking towards the surface, which has supernaturally gotten VERY close to the cave's top, like you can reach out and touch it. it's beautiful and there's shimmering light coming out of the surface. the launcher is destroyed
    // maybe there's  a part where we think the launcher is still working and SP3 is gonna use it and MC is like wait, no! but then SP3 tosses it away
// SP3 doesn't look back and swims up. then, a stream of merpeople converge in and out the exit, dropping their tangle preventers behind.

        
// evnetually people stop flooding in, and current starts pulling swimmer towards edge.
    // virgin is there waiting for you, and you swim together back to world 1. there's barely anyone else.
    
== virgin2 ==
-> npcStart3 ->
MC: Everyone...... just.. again...
NPC: Are you okay?
~pause(4)
NPC: It's time to migrate.
-> npcEnd ->
-> END
    
// END OF CHAPTER 3

// ISABELLE COMMENT: random ending thoughts - what if the virgin is entangling? what if SP3 and the mc get into the rocket launcher together? what if SP3 calls for people to take their tangle preventers off? what specifically is destroying the rocket launcher.
    
VAR talkedToVirgin=false
    
== virgin ==
// they look even more holy and isolated than usual. there's a litteral glow around them?
# color: ffae1e
-> npcStart3 ->
{ 
    - talkedToVirgin:
        NPC: Be careful.
        MC: I will be.
    - else:
        -> chat ->
}
-> npcEnd ->
-> END
= chat
NPC: Are we still friends?
MC: Of course we are. What is that supposed to mean?
NPC: We just haven't chatted in a while.
// pause 
MC: Alright.
+   [Let's chat.]
    MC: Let's make up for it.
+   [I'm busy.]
    -> npcEnd ->
    -> END
- NPC: Strange world, isn't it?
MC: I guess so.
NPC: Lots of panic and paranoia. The current is shifting.
MC: I think some of what people in there are saying is.. interesting.
NPC: Well. At least it's better than the previous world.
~pause(2)
NPC: We haven't really spoken since then.
MC: Yeah.. That is true.
NPC: I heard you were enjoying yourself there at the end.
+   [Not to the end.]
    MC: I wouldn't say all the way to the end.
    NPC: Hm.
    So...
+   [What's that supposed to mean?]
    MC: What's that supposed to mean?
    NPC: Nothing. Just that some people talk.
    MC: And what do they say?
    NPC: That you were Enkidu's special guest.
    MC: ...
    Sure.
    I don't think I really belonged though.
+   [Sure.]
    MC: Sure.
    NPC: So..
-  NPC: What exactly happened in there?
+   [Embellish.]
    MC: Well we.. had this really beautiful moment where we all felt connected.
    And then, it just sort of came to an end. We parted ways. And that was that.
+   [Be honest.]
    MC: I was having fun with all of them and eventually I drifted off and..
    I woke up and they were gone.
    Just like that.
+   [Don't talk about it.]
    MC: There's not much to say.
- NPC: Did you.. try to go to the surface as well?
+   [Yes.]
    MC: Yes.
    NPC: ...and?
    ++  [I couldn't breathe.]
        MC: My body just...
        I guess it didn't change.. all the way. I couldn't breathe.
        ~ pause(2)
    ++  [I didn't like it.]
        MC: It wasn't all it was made up to be.
        NPC: Oh really? What was it like then?
        MC: Um... Well I didn't see much.
        NPC: So how did you know it wasn't all it was made up to be.
        MC: Uh...
        It just didn't feel right. Whatever.
        ~pause(2)
    ++  [I came back.]
        MC: I decided to come back.
        ~pause(2)
        NPC: Why?
        MC: I just did.
        ~pause(2)
        NPC: You don't wanna tell me anything else about what it was like?
        MC: I thought you didn't care about that sort of thing.
        ~pause(2)
        NPC: Okay.
+   [No.]
    MC: No.
    ~pause(2)
    NPC: I see.
+   [Deflect.]
    MC: Does it matter?
    ~pause(2)
    NPC: I think it does.
    MC: Well I'm here now.
    NPC: I understand that.
    ~pause(2)
- NPC: So then, do you have any takeaways from all this then?
+   [I don't like your tone.]
    MC: I don't like the way you're speaking to me currently.
    // pause 
    NPC: I just asked a question.
    MC: A very pointed and judgemental one, clearly.
    NPC: Not necessarily.
    // pause 
    NPC: Okay, well.. How do you feel afer that whole thing?
+   [No more entanglement.]
    MC: I'm never entangling again, that much is certain.
    NPC: I've heard this before.
    MC: This time I mean it more.
    NPC: Good. I'm glad.
    So then, now that that's over...
+   [Entangle all the way.]
    MC: Entangling is great and I'm never quitting it.
    NPC: ...
    MC: I wish I was entangling right now. It sucks that everyone here is suddenly so against it.
    NPC: This isn't funny.
    MC: I'm not joking.
    NPC: ...
    NPC: Can you just be serious?
-NPC: How are you REALLY doing?
+   [Great.]
    MC: I feel a total sense of clarity. It's amazing really.
    NPC: Deflecting will get you nowhere.
    ++  [Deflect more.]
        MC: Seriously. I see now that I was being led astray by the desert-ers and that to be by myself is not so bad after all.
        NPC: The "desert-ers"..
        MC: Yeah, what about it?
        NPC: Nothing. It's just kind of a silly word.
        MC: ...
        NPC: I feel like...
        I don't think you're being honest with me. I think you're very sad because you were left behind. Again.
        It's obvious.
        ~ pause(2)
        NPC: And what I dislike is that it feels like you care much more about the surfaceans than the rest of us.
        Like you're so desperate to be with those who want nothing to do with you. With us.
        We're still here. I'm still here. Does that matter to you?
         MC: That's not what I meant..
        NPC: What did you mean?
    ++  [Be real.]
        MC: I was abandoned by everybody else. How do you think that makes me feel?
        NPC: What do you mean by "everybody else"?
        MC: I mean..
        NPC: I'm here now. Lots of us are. Do we not matter? Are the surfaceans somehow more... important?
        Why do you care about those who don't care enough to stay?
+   [Empty.]
    MC: I feel empty.
    MC: I guess.. maybe for a moment there, it felt like things did make sense. For once.
    MC: And now it's gone.
    NPC: Like there's nothing else to look forward to?
    MC: ...I guess so. Yeah.
    NPC: What about the rest of us?
    MC: What?
    NPC: We're still here. Lots of us are. 
    If there's nothing else for you to look forward to, what should the rest of us do? Just lie down and die?
    MC: I don't understand what you're saying.
    NPC: Why do you care so much about something that's clearly just not for you?
+   [Alone.]
    MC: I feel all by myself.
    Everyone left.
    NPC: How do you think that makes me feel?
    MC: What?
    NPC: You said everyone left. Am I not part of everyone? What about everyone else in this world?
    I'm here now. Lots of us are. Do we not matter? Are the surfaceans somehow more... important?
    Why do you care about those who don't care enough to stay?
- MC: I don't know! I don't know why I care.
I don't even want to go to the surface.
~ pause(2)
NPC: What you need is a sense of purpose.
MC: A.. what?
NPC: It can't just be reading coralnet. There's none in this world anyway.
MC: Actually, that's not true.
NPC: Okay, well. You need something else. Something to do and look forward to. Something with a bigger meaning.
MC: Aren't we... just supposed to go with the flow?
NPC: "Supposed to"?
MC: ...Yeah?
NPC: Who's doing the supposing?
MC: Um.. I don't know. Everyone?
It's kind of just.. what we do, no?
NPC: "Go with the flow"...
I'm beginning to think that's not sustainable anymore.
MC: Well, what about you?
What's your sense of purpose?
~pause(4)
NPC: Anyway. Everyone else here is very panicky.
They're kind of just reacting to their fear and having that bounce against each other. It's not healthy.
I can understand feeling like you don't belong when people are acting so silly.
MC: I noticed you're not wearing a tangle preventer.
NPC: I don't need that silly accoutrement. I know my truth.
Besides, I'm sure most preventer-wearers are really just indulging in some perverse denial-based titillation practice.
MC: They're doing.. what?
NPC: The tangle-preventers are preventing nothing at all. It's more like a replacement. A temporary one, too.
MC: Is that bad?
NPC: True purity is achieved in the head. It's about your mindset.
+   [How do I achieve it?]
    MC: How do I achieve it?
    NPC: You just need to shift your mind. 
    Think no more of the entanglement, or the surface, or your ex. Find another point of focus.
    MC: Okay, but what?
    NPC: I can't choose that for you.
    NPC: What do you like?
    ++  [Coralnet.]
        NPC: Maybe not that one.
    ++  [Swimming.]
        NPC: ...that's a start.
    ++  [Harmonizing.]
        NPC: That's good. 
        Some, in this world, would have you believe harmonizing is the problem. That it is vile. But it is only because of their intentions.
        The act itself is fine. It's how we've always communicated.
        MC: ...Yeah. You just need to.. shift your mind.
        NPC: Exactly.
+   [What's your purpose?]
    MC: You didn't answer me earlier. What is your purpose?
    ~ pause(2)
    NPC: Perhaps it is... to lead the way. To show the example.
    MC: ...which is?
    NPC: That there is an entanglement-less path. That you can shift your mind if you just decide to.
    MC: You make it sound easy.
    NPC: I know it may not be so for everyone else. But I can prove that it is possible, by continuing to be.
    MC: I noticed you have some followers.
    NPC: ...pay them no mind.
    ~ pause(2)
+   [Why are you like this?]
    MC: Why are you like this?
    NPC: Like what?
    MC: So judgemental. It feels like you always need to feel above everyone else.
    ~pause(2)
    NPC: That is not true. I am not like that.
    MC: It's just what I'm observing.
    NPC: Well. I appreciate your honesty. But I too am only observing. So that is that.
    MC: ...
- MC: Okay.
NPC: What will you do now?
MC: Well.. There's someone I've actually been talking to, on the coralnet. And.. maybe I'll try to meet with them.
NPC: Oh. Really? After everything we just talked about?
+   [It's not like that.]
    MC: It's not like that! It's...
    I just want to talk to them. It's nice. It's chill.
    NPC: ...
+   [Mind your business.]
    MC: I don't want to hear it. What I do is my business.
    NPC: Wow. Okay then.
+   [Say nothing.]
    MC: ...
    NPC: Okay. Well.
- NPC: I guess there's probably nothing I can say to dissuade you.
NPC: Well. I still hope for you to be careful.
I don't want you getting hurt anymore.
MC: Okay then.

- ->->

// + can the protag change in some way? maybe become more vocal about wants or ask more questions
// + can the beneathlings be more distinct, have their own personalities?
// + can i show the mc's pity more 
// + how do i have choice and let the player express themself more while keeping thoroughline
    
   
   
   
   
   
    
// stuff to fit in at some point:




    
// generic NPC from world 2 who's not like the others
    
// "let's break off into discussion groups" npc




// OLD STUFF

// === virgin ===
// # color: ffae1e
// NPC: Would you like to chat?
// MC: You know you don't always have to ask like that?
// NPC: Like what? I'm just trying to be considerate.
// -> END

// === conspiracist ===
// [...]
// MC: ...and no matter what I do I just can't stop loving them. I thought that entangling would maybe distract or make me forget about them. But it doesn't. It just makes their absence wider.
// Conspiracist: Wow, you're really fucking pathetic?
// MC: Hey! What the hell?!
// Conspiracist: What?
// MC: That's.. really rude! I was opening up to you.
// Conspiracist: I was just being honest. You sounded really pathetic.
// MC: Stop saying that!
// ...
// Conspiracist: It's not your fault that you're pathetic.
// MC: ...
// [...]
// -> END