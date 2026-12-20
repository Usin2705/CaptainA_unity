# Legacy GPT vision grading (`GPTRatingVision`)

This documents a coroutine removed from `Assets/Scripts/Legacy/Managers/NetworkManager.cs`, so
that the reason it went is recorded and so it can be restored deliberately rather than
rediscovered by accident.

The newer speech assessment path is the DTA server
([aalto-speech/dta-server](https://github.com/aalto-speech/dta-server)). The older pronunciation
server is documented in
[`legacy_pronunciation_server.md`](legacy_pronunciation_server.md).

## What it did

`GPTRatingVision(GameObject scoreButtonGO, string transcript, bool isFinnish = true)`
graded the "describe the picture" task by sending **both** the user's transcript and the
picture itself to a vision model, so the model could compare what the user said against
what was actually in the image.

Roughly:

1. Load `describeImage.png` from `Application.persistentDataPath`, falling back to
   `Resources/GenAI/describeImage` and saving a copy if the file was missing.
2. Base64-encode it and inline it as a `data:image/jpeg;base64,...` image URL.
3. Build a long grading prompt inline in the method — the only place that prompt existed.
   It asked for five scored sections (Corrected/Suggested Description, Accuracy of
   Description, Vocabulary, Pronunciation, Grammar, Overall), each 1-5, with the final
   rating as the last three characters of the response.
4. POST to Aalto's Azure gateway at
   `aalto-openai-apigw.azure-api.net/v1/openai/gpt4-vision-preview/chat/completions`,
   authenticating with `Ocp-Apim-Subscription-Key`.
5. Put the last three characters of the reply on the score button and store the full
   response in `chatGPTGrading`.

## Why it was removed

- **The model is retired.** It targeted `gpt-4-vision-preview`, which no longer exists.
  The request could not succeed as written.
- **It had no callers.** The method was `private` and nothing in the project invoked it.
  The live describe-task path at the time was `GPTTranscribeWhisper` → `GPTRatingText`, which
  handled images for task types `C` and `C2` inline using `gpt-4o` and OpenAI directly. Both
  have since been removed too.
- It was 128 lines, roughly a tenth of `NetworkManager.cs`, and made the file harder to
  read for no working behaviour.

## Restoring it

The code is in git history. The last commit containing it is `e6a4922`
("feat: add option to access ASA func from code"):

```bash
git show e6a4922:Assets/Scripts/Managers/NetworkManager.cs > /tmp/old_NetworkManager.cs
# GPTRatingVision was lines 957-1084 of that file
```

If you do restore it, note:

- The endpoint and model both need replacing. `GPTRatingText`, in the same commit, already
  called `gpt-4o` via OpenAI directly, so it is probably a better starting point than the
  vision-specific coroutine.
- The grading prompt was embedded in the method rather than in `TextUtils` or `Secret`,
  unlike every other prompt in the project. It is only recoverable from that commit.

## Secret fields it depended on

`Secret.cs` is gitignored, so these field names are recorded here. Values are not in the
repository — ask a maintainer.

| Field             | Used for                                                                                 |
| ----------------- | ---------------------------------------------------------------------------------------- |
| `AZUREGPT_API`    | `Ocp-Apim-Subscription-Key` header on the Aalto Azure gateway                            |
| `AALTO_GPT4O_URL` | The gateway's GPT-4o endpoint, used by the commented-out Azure branch in `GPTRatingText` |

Both fields were removed from
[`Secret.cs.template`](../../Assets/Scripts/Utils/Secret.cs.template) along with the last code
that could have read them. Add them back to `Secret.cs` if code restored from `e6a4922` needs
them to compile.
