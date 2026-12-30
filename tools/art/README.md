# Buddy art

Python scripts that draw every buddy in every pose at 48x32 pixels and write them into `src/DesktopBuddy.Core/CatBreedArt.cs`:
the original cat, Bean, Wisp, Puff, Pebble and Sprout (each in a cartoon and a realistic look), the nine dogs (Mocha, Juniper,
Domino, Pip, Toast, Clover, Waffles, Hazel and Peaches) and the ten birds (Ember, Blueberry, Acorn, Sunny, Kiwi, Skye, Inky,
Slate, Nugget and Rosehip). The app shows them at 2x, 96x64.

- `posekit.py`, `dogkit.py`, `birdkit.py`: the poses (where the body, legs, tail and head go, and the dog's bone poses and the
  bird's hops, wingbeats, preening, pecking and singing), written in the coordinates of the old 30x20 frame.
- `hires.py`: the drawing kit. It draws those pose shapes 1.6 times finer on the 48x32 grid, fits the pose into the frame,
  and colours it: light along the top edges, shade along the bottom, a seam where a near part overlaps a far one, and an
  outline in a deep shade of whatever it surrounds (the cartoon cats get one dark outline instead).
- `cats.py`, `dogs.py`, `birds.py`: the heads (the cartoon cats are chibi: a kitten-sized body under a bigger head with big eyes and blush, in flat colours with one dark outline), faces, ears, beaks and crests drawn where each pose puts them, and every
  buddy's coat or plumage. The original cat's colours are kept as recipes (a coat role plus steps), so the app can colour it
  in the fur colour and pattern picked in Settings (`Recipe` in `CatPixels.cs` does the same steps as `hires.py`).
- `extras.py`: the Christmas hat, sweat drop and snot bubble. `python3 extras.py <folder>` writes a sheet of every buddy
  wearing the hat.
- `sprites.py` and `sprites/`: buddies made from generated images instead of drawn poses (the Shiba, the
  Poodle, the grey and orange tabby cats and the budgie). Each `sprites/<name>.json` holds the palette and every pose as rows of 48 letters, 32 rows tall unless
  `SPRITES` gives the buddy its own height (the Poodle and the tabbies are 40, the most the app allows); `sprites.py` finds the head, skull top
  and nose in each frame for the hat, sweat drop and bubble (a bird's beak stands in for the nose), and draws the bone on.
  The budgie's seeds are part of its PeckA and PeckB frames (palette letter `s`). `python3 sprites.py <folder>` writes a
  pose sheet with the hat and bone on.
- `export_cs.py`: writes the C# file, and works out where the hat, sweat drop and bubble go in each pose and where the tray
  icon is cut from. It stops if any pose is cut off at the frame edge or has no room for a drop or bubble.
- `site_art.py`: renders the website's GIFs (`site/assets`) from the same drawings.
- `sheet.py`: pose sheets for looking at the art.

Needs Python 3 and Pillow. After changing a drawing, run `python3 export_cs.py` and `python3 site_art.py` from this folder
and commit the regenerated files.
To see the buddies, `python3 cats.py <folder>`, `python3 dogs.py <folder>` and `python3 birds.py <folder>` write a sheet of
every pose for each buddy and an overview of all of them; add buddy names to draw only those.

The yarn ball (`YarnBall.cs`) and the poop pile, splat and dust puff (`Poop.cs`) are drawn in the C# files themselves.
