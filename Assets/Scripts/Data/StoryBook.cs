using System.Linq;

namespace MemoryShop.Data
{
    /// <summary>
    /// Voice and stories of the shop. Granny Lanh (the old seamstress) receives every order and talks
    /// to the player while they patch; each order belongs to someone in the neighbourhood.
    /// One entry per level (1-20 from the 20-level content sheet): client, item, the client's words (opening),
    /// thanks, the after-story (memory), keepsake and the before/after pictures. Level names live in levels.json.
    /// </summary>
    public static class StoryBook
    {
        /// <summary>A neighbour who brings orders: face sticker, full-body pose (null = none painted) and portrait colour.</summary>
        public sealed class Client
        {
            public string id, name, face, pose, color;
        }

        public sealed class Order
        {
            public string client, item, opening, thanks, memory;
            public string clientId, keepsake, keepsakeIcon, art, artBefore, flaw;
        }

        static readonly Client[] clients =
        {
            new Client { id = "granny", name = "Granny Lanh", face = "Candy/stickers/avatar_granny", pose = "Candy/poses/granny_quilt", color = "#B48CF2" },
            new Client { id = "bin", name = "Little Bin", face = "Candy/stickers/sticker_bin", pose = null, color = "#FFE8A3" },
            new Client { id = "tung", name = "Mr. Tung", face = "Candy/stickers/sticker_tung", pose = null, color = "#D9F2EF" },
            new Client { id = "hanh", name = "Teacher Hanh", face = "Candy/stickers/face_hanh", pose = "Candy/poses/pose_hanh", color = "#BFEDE8" },
            new Client { id = "bay", name = "Grandpa Bay", face = "Candy/stickers/face_bay", pose = "Candy/poses/pose_bay", color = "#FFE08A" },
            new Client { id = "thu", name = "Sister Thu", face = "Candy/stickers/face_thu", pose = "Candy/poses/pose_thu", color = "#FFD3CC" },
            new Client { id = "minh", name = "Young Minh", face = "Candy/stickers/face_minh", pose = "Candy/poses/pose_minh", color = "#D7E8B8" },
            new Client { id = "phuc", name = "Uncle Phuc", face = "Candy/stickers/face_phuc", pose = "Candy/poses/pose_phuc", color = "#FFE8A3" },
            new Client { id = "duong", name = "Painter Duong", face = "Candy/stickers/face_duong", pose = "Candy/poses/pose_duong", color = "#E4DCF7" },
            new Client { id = "dao", name = "Great-Granny Dao", face = "Candy/stickers/face_dao", pose = "Candy/poses/pose_dao", color = "#F3E6FF" },
        };

        /// <summary>Client by id ("bay") or display name ("Grandpa Bay"); null for someone without art (e.g. "A regular").</summary>
        public static Client ClientOf(string idOrName) => clients.FirstOrDefault(c => c.id == idOrName || c.name == idOrName);

        static Order O(string clientId, string item, string keepsake, string keepsakeIcon, string art, string artBefore, string flaw, string quote, string thanks, string story)
            => new Order
            {
                clientId = clientId, client = ClientOf(clientId).name, item = item, keepsake = keepsake, keepsakeIcon = keepsakeIcon,
                art = art, artBefore = artBefore, flaw = flaw, opening = quote, thanks = thanks, memory = story,
            };

        // Levels 1-20, in order (index = level id - 1).
        static readonly Order[] orders =
        {
            O("granny", "her picnic blanket", "Picnic ribbon", "Candy/items/ribbon", "Candy/album/picnic", "Candy/album/item_01_blanket_before", "Two worn squares",
                "Grandpa and I had our first picnic on this. Make it bright again, dear.",
                "Oh my, it looks just like the day it was new. Thank you, dear!",
                "Grandpa and Granny had their first picnic on this blanket. Now it has two new patches, one for each of them."),
            O("bin", "his teddy bear", "Teddy's button", "Candy/items/button", "Candy/album/teddy", "Candy/album/item_02_teddy_before", "Missing an ear",
                "My teddy lost his ear chasing butterflies! Can you fix him?",
                "Bin hugs his teddy so tight the stitches squeak!",
                "Bin hugged his bear so tight when it came back, the stitches squeaked."),
            O("tung", "the old window curtain", "Curtain tassel", "Candy/items/tassel", "Candy/album/curtain", "Candy/album/item_03_curtain_before", "Faded in one corner",
                "The sun has faded one corner. Could you make it bright again?",
                "My window looks just like the day my wife hung it. Thank you, young lady!",
                "The morning light dances through Mr. Tung's window again, just like when his wife first hung it."),
            O("hanh", "her rainy-day tote", "Umbrella charm", "Candy/items/keep_04_umbrella", "Candy/album/item_04_tote", "Candy/album/item_04_tote_before", "Torn at the bottom",
                "My tote carries forty notebooks a day. The bottom finally gave up!",
                "My tote is stronger than ever. Thank you, Mai!",
                "Teacher Hanh's tote is ready for the rainy season, and so are her students' notebooks."),
            O("bay", "the porch hammock", "Rope knot", "Candy/items/keep_05_ropeknot", "Candy/album/item_05_hammock", "Candy/album/item_05_hammock_before", "Faded by the sun",
                "This hammock has rocked three generations. The sun has faded it.",
                "I can hear a very good nap calling me. Thank you!",
                "Grandpa Bay napped in his hammock the same afternoon. He says it rocks even better now."),
            O("thu", "the letter pouch", "Wax seal", "Candy/items/keep_06_waxseal", "Candy/album/item_06_pouch", "Candy/album/item_06_pouch_before", "Torn on the bridge",
                "My pouch tore on the bridge. A letter almost flew into the river!",
                "Not one letter will slip out now. Thank you!",
                "Every letter in town now rides safely in Sister Thu's mended pouch."),
            O("minh", "his father's jacket", "Brass badge", "Candy/items/keep_07_badge", "Candy/album/item_07_jacket", "Candy/album/item_07_jacket_before", "Worn through",
                "This was Dad's jacket. I want to wear it to the river festival.",
                "It's still too big, but it's so warm. Thank you!",
                "Minh wore his father's jacket to the festival. The sleeves are still too long, and he loves it."),
            O("phuc", "his lucky apron", "Wooden price tag", "Candy/items/keep_08_pricetag", "Candy/album/item_08_apron", "Candy/album/item_08_apron_before", "Ripped pocket",
                "My lucky apron! The pocket ripped right where I keep my coins.",
                "My lucky apron is back! Here, have a mango.",
                "Uncle Phuc's coins jingle safely again. He gave Mai a free mango for luck."),
            O("phuc", "the market awning", "Paper lantern", "Candy/items/keep_09_lantern", "Candy/album/item_09_awning", "Candy/album/item_09_awning_before", "Torn by the wind",
                "A gust tore my fruit stall awning. My mangoes are getting sunburnt!",
                "Shade for my mangoes again. You're a star!",
                "The awning shades Uncle Phuc's fruit again. The mangoes say thank you."),
            O("bin", "his many-pocket toy bag", "Glass marble", "Candy/items/keep_10_marble", "Candy/album/item_10_toybag", "Candy/album/item_10_toybag_before", "Full of holes",
                "All my toys keep falling out of the holes!",
                "My toys stay in now! Every single one!",
                "Bin counted every toy twice. Not a single marble escaped."),
            O("hanh", "her school scarf", "Chalk heart", "Candy/items/keep_11_chalkheart", "Candy/album/item_11_schoolscarf", "Candy/album/item_11_schoolscarf_before", "A moth hole",
                "A moth ate a hole in my scarf, right before the school photo!",
                "Just in time for the photo. Thank you, Mai!",
                "Teacher Hanh smiled in the school photo, scarf and all."),
            O("minh", "his kite tail", "Paper kite charm", "Candy/items/keep_12_kite", "Candy/album/item_12_kitetail", "Candy/album/item_12_kitetail_before", "Snapped in a tree",
                "My kite tail snapped on the tallest tree on the hill.",
                "It's flying again! Look how high!",
                "Minh's kite flew higher than the school bell tower."),
            O("bin", "his pencil case", "Tiny pencil", "Candy/items/keep_13_pencil", "Candy/album/item_13_pencilcase", "Candy/album/item_13_pencilcase_before", "Split along the side",
                "My pencil case split and my crayons rolled under the desk.",
                "No more crayons under the desk!",
                "Bin's crayons are safe. He drew Mai a picture to say thanks."),
            O("duong", "her unfinished canvas", "Paintbrush", "Candy/items/keep_14_brush", "Candy/album/item_14_canvas", "Candy/album/item_14_canvas_before", "A torn canvas",
                "I tripped and tore my painting. Can fabric save it?",
                "The patches look like they were always part of it!",
                "Painter Duong says the patches are now her favourite part of the painting."),
            O("bay", "his promise scarf", "Knitted heart", "Candy/items/keep_15_knitheart", "Candy/album/item_15_promisescarf", "Candy/album/item_15_promisescarf_before", "Worn thin",
                "My wife knitted this scarf for me. I promised to keep it forever.",
                "Warm again, just like the day she made it.",
                "Grandpa Bay keeps his promise. The scarf is warm again."),
            O("thu", "her winter mittens", "Snowflake pin", "Candy/items/keep_16_snowflake", "Candy/album/item_16_mittens", "Candy/album/item_16_mittens_before", "Holes in the fingers",
                "My mittens have holes, and the winter mail route is long.",
                "Toasty fingers all winter long. Thank you!",
                "Sister Thu delivered letters through the snow with toasty hands."),
            O("duong", "the fair banner", "Rosette ribbon", "Candy/items/keep_17_rosette", "Candy/album/item_17_banner", "Candy/album/item_17_banner_before", "In tatters",
                "The fair opens tomorrow and the banner is in tatters!",
                "The fair will look wonderful tomorrow!",
                "The Winter Fair opened under the brightest banner in town."),
            O("tung", "the family New Year quilt", "Red lucky envelope", "Candy/items/keep_18_luckyenvelope", "Candy/album/item_18_newyearquilt", "Candy/album/item_18_newyearquilt_before", "A worn corner",
                "Our family quilt comes out every New Year. One corner is worn.",
                "Our New Year quilt is ready for the whole family!",
                "Mr. Tung's family wrapped up in the quilt to watch the New Year fireworks."),
            O("dao", "her old wedding dress", "Lace flower", "Candy/items/keep_19_laceflower", "Candy/album/item_19_weddingdress", "Candy/album/item_19_weddingdress_before", "Old and fragile",
                "I wore this dress seventy years ago. My granddaughter will wear it next.",
                "It looks just like the day I wore it.",
                "Great-Granny Dao cried happy tears. The dress is ready for another wedding."),
            O("granny", "the shop's quilt", "Golden thimble", "Candy/items/keep_20_goldthimble", "Candy/album/item_20_shopquilt", "Candy/album/item_20_shopquilt_before", "Its last patches",
                "Our shop quilt holds a patch from every order. Let us finish it together.",
                "From now on the shop is yours, dear. I trust you.",
                "Every friend Mai helped now has a patch in the shop quilt. Granny says Mai is a true mender now."),
        };

        // Levels 22 and 23 (the Delta and Ohm introductions) keep their earlier stories; 21 has none yet.
        static readonly Order deltaIntro = new Order
        {
            client = "Bin's mom", item = "a many-pocket toy bag",
            opening = "Bin's toy bag. The two sides of a Delta line must be different shapes.",
            thanks = "Bin promises to tidy his toys from now on. This week, at least.",
            memory = "Bin named every pocket: the dinosaur pocket, the car pocket, the secret pocket. The secret pocket holds a candy for Mom.",
        };
        static readonly Order ohmIntro = new Order
        {
            clientId = "dao", client = "Great-Granny Dao", item = "her old wedding dress",
            opening = "Great-Granny Dao's wedding dress. Both sides of an Ohm line must be the same shape, rotated or flipped.",
            thanks = "Granny Dao wipes a tear: the new seams match the old ones so well.",
            memory = "Sixty years ago she crossed a bamboo bridge in this dress. Next week her granddaughter will cross a concrete one, in the same dress.",
        };

        static readonly string[] defaultMemories =
        {
            "Bà bảo: đồ vật cũ giữ hộ mình",
            "Mùi nắng vẫn còn trên tấm vải",
            "Không phải vết rách nào cũng cần giấu đi",
        };

        public static Order For(int number)
        {
            if (number >= 1 && number <= orders.Length) return orders[number - 1];
            if (number == 22) return deltaIntro;
            if (number == 23) return ohmIntro;
            return new Order { client = "A regular", item = "something old", opening = "Someone left an old keepsake. Let's mend it, dear!", thanks = "They thank you so much.", memory = null };
        }

        /// <summary>
        /// Room behind the order card and the sewing table, by story chapter (file name under Candy/bg):
        /// 1-5 Granny's parlour, 6-10 the market, 11-15 the school, 16-20 the Winter Fair, anything else the parlour.
        /// </summary>
        public static string RoomFor(int levelId) =>
            levelId >= 6 && levelId <= 10 ? "bg_ch2_market" :
            levelId >= 11 && levelId <= 15 ? "bg_ch3_school" :
            levelId >= 16 && levelId <= 20 ? "bg_ch4_winterfair" : "bg_ch1_parlour";

        /// <summary>Client of a level (null when the client has no art).</summary>
        public static Client ClientFor(int number) { var o = For(number); return ClientOf(o.clientId ?? o.client); }

        public static string Memory(int id) => For(id).memory ?? "An old keepsake, mended whole again.";

        /// <summary>Designer-written memory wins; built-in placeholder text is replaced by the story.</summary>
        public static string Memory(LevelDefinition level)
        {
            string text = level.memory ?? "";
            int separator = text.IndexOf("\n\n", System.StringComparison.Ordinal);
            string body = separator < 0 ? text : text.Substring(separator + 2);
            foreach (var d in defaultMemories)
                if (body.StartsWith(d, System.StringComparison.Ordinal) || string.IsNullOrWhiteSpace(body))
                {
                    var story = For(level.number).memory;
                    if (!string.IsNullOrEmpty(story)) return story;
                }
            return body;
        }
    }
}
