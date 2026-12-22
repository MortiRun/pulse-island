# Optional companion integration

Pulse has 50 original pets, 30 mascots, custom emoji and animated stock emoji. Codex is **not required**. Optional synchronization is off by default. Select Settings → Features & integrations → Pet synchronization, then enable Pet from Codex. Supported installed Codex profiles can expose a built-in pet or a local custom pet. Pulse reads bounded local choice/artwork metadata without logging in or collecting chat messages. Built-in artwork may be requested from the fixed public OpenAI CDN with no cookies or user credentials. Local custom atlases are read from the current user’s standard .codex/pets folder. If selection is ambiguous, unsupported or unavailable, Pulse keeps the previous appearance.

Cloud-only custom pets and a universal native Dot profile sync are not supported. A separately prepared local companion set may be used through the optional companion connection menu. Users must have permission to use any third-party artwork. Native Codex assets, session data, user identifiers and the private rendering/sync bridge are not included in the repository.

## Local files

The application-owned local data folder is %LOCALAPPDATA%\PulseIslandPortable.

- A local PNG atlas in Companions\Companion.png can use a 1536×2288 canvas (11 rows of 192×208 cells).
- Local custom Codex pets may use PNG or WebP atlases of 1536×1872 or 1536×2288, through a local pet.json manifest.
- Dot portrait file: Companions\Avatar.png (96–512 px); optional motion data in Companions\AvatarFrames. motion.tsv contains tab-separated clip name, frame count, frame duration in milliseconds and distinct-frame count. The PNG grids use 8 columns and 144-pixel cells.
- The local DotCloud bank contract accepts a completely prepared set containing Avatar.png, AvatarFrames/motion.tsv and complete.on. Its revision directory uses a 24-character lowercase hexadecimal key. When enabled, the current.txt marker selects a complete, validated bank. The previous appearance is retained if validation fails. This is a file-format contract, not a service for obtaining cloud avatars.
- The local PetCloud bank contract accepts a revision directory named by the lowercase SHA-256 of its atlas.png and a pet.json manifest containing id, sha256 and atlas. The current.txt marker selects the revision or off. The atlas must be a supported local PNG with its checksum verified.

Pulse does not guarantee compatibility with future changes in Codex’s storage formats. The companion menu remains available, including for users without Codex, so the optional integration can be disabled and original Pulse artwork used instead.
