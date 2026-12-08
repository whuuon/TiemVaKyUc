# Dear Threads – character poses

Each screen asks for a pose by name. If `Assets/Resources/Gck/Poses/<Role>_<pose>.png` exists, the game shows it.
If it doesn't, the animated base character stands in with matching body language (hop, tilt, lean).
Add new PNGs (transparent background, full body, about 900–1100 px tall, feet at the bottom edge) and they appear automatically.

| File name | Used on | What the pose should show |
|---|---|---|
| `Grandma_explain.png` | Granny's Orders, Order story, How to Play | One hand raised, palm open, explaining kindly; book tucked under the other arm |
| `Grandma_happy.png` | Memory Mended, title screen | Both hands clasped at her chest, eyes closed in a big smile |
| `Grandma_hug.png` | Memory Quilt, Memory page, Profile | Hugging a folded patchwork quilt to her chest |
| `Seamstress_checklist.png` | Daily Tasks | Holding a small paper checklist and a pencil, winking |
| `Seamstress_cheer.png` | Awards, title screen | Jumping with one fist in the air, scissors in the other hand |
| `Seamstress_think.png` | Bag | Finger on chin, looking up, thinking |
| `Seamstress_pose.png` | Outfits, Profile | Hand on hip, showing off her patched apron |
| `Merchant_present.png` | Thread Shop, Buy, My Threads, Profile, title | Presenting a tray of thread spools with both hands, warm grin |
| `Merchant_happy.png` | Added to Bag | Thumbs up, laughing |

## Prompt template (use with your image tool, attach the current sprite as reference)

> Same character as the reference image, same face, hair, clothes, colours and painterly cozy-fantasy game art style.
> Full body, standing, facing slightly toward the viewer, transparent background, soft studio lighting, no shadow on the floor.
> Pose: **{pose description from the table}**.
> Keep proportions identical to the reference. Mobile game character sprite, high detail, clean edges.

References: `Assets/TiemVaCharacters/Sprites/Grandma.png`, `Seamstress.png`, `Merchant.png`.
