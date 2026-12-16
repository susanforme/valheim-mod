using UnityEngine;

namespace HypnoCode.Dummy;

internal static class Banter
{
	private static readonly string[] Idle = new string[26]
	{
		"The only easy day was yesterday, son.", "Back in the delta we slept in shifts. In trees. With a spear. Don't ask about the snake.", "I don't know but I've been told, a troll hits hard but he's real old!", "Two is one, one is none. Bring a spare sword.", "I once carried a boat on my head for a whole week. Never found out why.", "Mud, cold water, sand in the boots. That's a Tuesday.", "Slow is smooth, smooth is fast. Feel that? That's smooth.", "Hooyah! ...What? It's just a thing we say where I'm from.", "If you're cold, you're alive. If you're cold and wet, you're a professional.", "We had frogs back then. Ate them too. Tastes like boar. Everything tastes like boar.",
		"Quiet professionals don't talk this much. I'm retired.", "Hell week taught me two things: sleep is a rumour and a dry sock is a feast.", "I'm not saying I won the war. I'm saying it stopped after I got there.", "Sugar cookie! That's what we called a muddy recruit. You are a very sweet one.", "Night vision? We had a moon and a prayer.", "Eat your berries, they fix the knees. Don't ask me how I know.", "Ring the bell? There's no bell, boy. There's only the next swing.", "Sound off! One, two! Three, four! Break it down: one, two, three, four, ONE-TWO-THREE-FOUR!", "My knees are older than the Black Forest and twice as creaky.", "I'm not yelling. This is my indoor voice. We were mostly outdoors.",
		"Charlie Mike! Means keep going. Don't ask which Charlie.", "The jungle doesn't care about your feelings, kid. Neither do I. Carry on.", "I once crossed a river with a rope, a knife and a bad attitude. Two out of three held.", "Left! Left! Left, right, left! Who's got the sword? You've got the sword!", "Drop and give me twenty. Or thirty. I'm not your mother.", "EKHHH WE HAVE GO TO THE CHOPPA..."
	};

	private static readonly string[] Training = new string[14]
	{
		"Left, right, left! Hold that stance!", "Feet, hips, shoulders. Like a frog on a lily pad!", "One more swing. And another. And another. Good. You're still standing, that's all the medal you need.", "I don't know but I've been told, hit the dummy, don't be bold!", "Pain is just weakness leaving the body. Or a bad knee. Hard to tell at my age.", "Again! Slow is smooth, smooth is fast!", "You call that a swing? My grandmother swings harder. She was a swinger. Of axes.", "Breathe, kid. In through the nose. Out through the war.", "Good! Now do it for twenty more minutes. And then twenty more.", "Back in the delta they'd have made you do it with a log on your shoulder. Lucky you.",
		"Sound off! One, two! Three, four! Hit it once, hit it more!", "Don't look at me, look at the dummy! I'm the handsome one, I know.", "That's it. Ugly but effective. I like ugly but effective.", "EKHHH WE HAVE GO TO THE CHOPPA..."
	};

	private static readonly string[] Scolds = new string[7] { "COWARD!", "WHERE DO YOU THINK YOU ARE GOING, YOU COWARD?!", "QUITTER! MY GRANDMOTHER TRAINS LONGER!", "GET BACK HERE, SOLDIER! THE ONLY EASY DAY WAS YESTERDAY!", "TIRED ALREADY? WEAK! COWARD!", "DROP AND GIVE ME TWENTY, YOU COWARD!", "THE DUMMY DIDN'T QUIT ON YOU, COWARD!" };

	private static string last = "";

	internal static string Scolding()
	{
		return Scolds[Random.Range(0, Scolds.Length)];
	}

	internal static string Next(bool training)
	{
		string[] array = (training ? Training : Idle);
		int num = 0;
		string text;
		do
		{
			text = array[Random.Range(0, array.Length)];
			num++;
		}
		while (text == last && num < 6);
		last = text;
		return text;
	}
}
