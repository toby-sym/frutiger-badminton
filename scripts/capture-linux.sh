#!/usr/bin/env bash
set -euo pipefail

capture_dir="$PWD/artifacts/visual"
player="$PWD/build/StandaloneLinux64/FrutigerBadminton.x86_64"
mkdir -p "$capture_dir"
if [[ ! -x "$player" ]]; then sudo chmod +x "$player"; fi

# Give FMOD a silent ALSA device on runners without audio hardware. Unity may
# initialise FMOD even when -noaudio is supplied, so that flag alone is not enough.
printf 'pcm.!default { type null }\n' > "$capture_dir/asound.conf"
export ALSA_CONFIG_PATH="$capture_dir/asound.conf"
export capture_dir player
xvfb-run -a -s '-screen 0 1920x1080x24 +extension GLX' bash -c '
  set -euo pipefail
  is_smash_warning_cue() {
    grep -qE "smash[[:space:]-]*in|smash.*go[[:space:]]*(left|right|in|back)" <<< "$1"
  }
  export LIBGL_ALWAYS_SOFTWARE=1
  "$player" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -force-glcore -noaudio -logFile "$capture_dir/player.log" &
  player_pid=$!
  trap "kill $player_pid 2>/dev/null || true" EXIT
  window=""
  for ((attempt = 0; attempt < 60; attempt++)); do
    if ! kill -0 "$player_pid" 2>/dev/null; then
      echo "The capture player exited before opening a window."
      exit 1
    fi
    window="$(xdotool search --onlyvisible --pid "$player_pid" 2>/dev/null | head -n 1 || true)"
    if [[ -n "$window" ]]; then break; fi
    sleep 1
  done
  if [[ -z "$window" ]]; then
    echo "The capture player did not open a visible window."
    exit 1
  fi
  resize_game_window() {
    local width="$1" height="$2"
    local latest_window
    latest_window="$(xdotool search --onlyvisible --pid "$player_pid" 2>/dev/null | tail -n 1 || true)"
    if [[ -z "$latest_window" ]]; then
      echo "The capture player no longer has a visible window."
      exit 1
    fi
    window="$latest_window"
    xdotool windowsize "$window" "$width" "$height"
  }
  sleep 12
  import -window root "$capture_dir/title.png"
  xdotool windowfocus "$window"
  # Exercise horizontal home focus from the default Play selection at both sizes.
  xdotool key --clearmodifiers Right
  sleep .5
  import -window root "$capture_dir/title-home-right-1920x1080.png"
  resize_game_window 1280 720
  sleep 1
  import -window "$window" "$capture_dir/title-home-right-1280x720.png"
  xdotool key --clearmodifiers Left
  sleep .5
  import -window "$window" "$capture_dir/title-home-left-1280x720.png"
  resize_game_window 1920 1080
  sleep 1
  import -window root "$capture_dir/title-home-left-1920x1080.png"
  # Open Match Setup from its selected home button.
  xdotool key --clearmodifiers Return
  sleep 2
  import -window root "$capture_dir/match-setup-singles.png"
  xdotool key --clearmodifiers Right
  sleep 1
  import -window root "$capture_dir/match-setup-doubles.png"
  resize_game_window 1280 720
  sleep 2
  import -window "$window" "$capture_dir/match-setup-doubles-1280x720.png"
  resize_game_window 1920 1080
  sleep 2
  for key in Down Down Left; do
    xdotool key --clearmodifiers "$key"
    sleep .5
  done
  sleep 1
  import -window root "$capture_dir/match-setup-15.png"
  xdotool key --clearmodifiers Right
  sleep .5
  sleep 1
  import -window root "$capture_dir/match-setup-21-after-right.png"
  for key in Left Left; do
    xdotool key --clearmodifiers "$key"
    sleep .5
  done
  sleep 1
  import -window root "$capture_dir/match-setup-quick11.png"
  resize_game_window 1280 720
  sleep 2
  import -window "$window" "$capture_dir/match-setup-quick11-1280x720.png"
  resize_game_window 1920 1080
  sleep 2
  # Capture text and pace pips for each difficulty at 1080p and 720p.
  xdotool key Up
  sleep .5
  for level in relaxed club elite; do
    sleep .5
    import -window root "$capture_dir/match-setup-${level}-11-1920x1080.png"
    resize_game_window 1280 720
    sleep 1
    import -window "$window" "$capture_dir/match-setup-${level}-11-1280x720.png"
    if [[ "$level" == elite ]]; then
      cp "$capture_dir/match-setup-elite-11-1920x1080.png" "$capture_dir/match-setup-elite-11.png"
    fi
    resize_game_window 1920 1080
    sleep .5
    if [[ "$level" != elite ]]; then xdotool key Right; fi
  done
  # Preserve the quick-11 setup and compare Elite at the full match target.
  xdotool key Down
  sleep .5
  xdotool key Right
  sleep .5
  xdotool key Right
  sleep 1
  import -window root "$capture_dir/match-setup-elite-21.png"
  resize_game_window 1280 720
  sleep 1
  import -window "$window" "$capture_dir/match-setup-elite-21-1280x720.png"
  resize_game_window 1920 1080
  sleep 1
  xdotool key Escape
  sleep 1

  # Capture game-loop inputs and the payoff each shot creates.
  for key in Down Down Return; do
    xdotool key --clearmodifiers "$key"
    sleep 1
  done
  sleep 2
  import -window root "$capture_dir/how-to-play.png"
  resize_game_window 1280 720
  sleep 2
  import -window "$window" "$capture_dir/how-to-play-1280x720.png"
  resize_game_window 1920 1080
  sleep 2
  xdotool key Escape
  sleep 1
  # Exercise the title-menu settings: keyboard changes both audio levels and the
  # pointer drags the SFX slider directly.
  for key in Down Down Down Return; do
    xdotool key --clearmodifiers "$key"
    sleep 1
  done
  sleep 2
  import -window root "$capture_dir/settings-default.png"
  xdotool key Right
  sleep 1
  xdotool key Down
  sleep 1
  xdotool key Right
  sleep 2
  import -window root "$capture_dir/settings-keyboard-adjusted.png"
  xdotool mousemove --window "$window" 700 536
  xdotool mousedown 1
  xdotool mousemove --window "$window" 870 536
  xdotool mouseup 1
  sleep 2
  import -window root "$capture_dir/settings-mouse-adjusted.png"
  xdotool key Escape
  sleep 1
  # Run the capture match at Elite doubles and first to 11 so a result screen
  # is likely to appear during the extended scan.
  xdotool key Left
  sleep .6
  xdotool key Return
  sleep .6
  for key in Down Down Left Left Down Return; do
    xdotool key --clearmodifiers "$key"
    sleep .6
  done
  sleep 8
  import -window root "$capture_dir/court.png"
  resize_game_window 1280 720
  sleep 2
  import -window "$window" "$capture_dir/court-1280x720.png"
  xdotool key F1
  sleep 2
  import -window "$window" "$capture_dir/full-controls-1280x720.png"
  xdotool key F1
  sleep 1
  import -window "$window" "$capture_dir/compact-controls-1280x720.png"
  xdotool key Escape
  sleep 1
  import -window "$window" "$capture_dir/pause-menu-1280x720.png"
  for key in Down Down Return; do
    xdotool key --clearmodifiers "$key"
    sleep .5
  done
  sleep 1
  import -window "$window" "$capture_dir/pause-guide-1280x720.png"
  resize_game_window 1920 1080
  sleep 2
  import -window root "$capture_dir/pause-guide-1920x1080.png"
  xdotool key Escape
  sleep 1
  import -window root "$capture_dir/pause-menu-1920x1080.png"
  xdotool key Escape
  sleep 1
  import -window root "$capture_dir/compact-controls.png"
  xdotool key F1
  sleep 2
  import -window root "$capture_dir/full-controls-1920x1080.png"
  xdotool key F1
  sleep 2
  # Keep the live rally at the smaller resolution to lighten software rendering
  # and make scripted keyboard checks more responsive.
  resize_game_window 1280 720
  sleep 2
  # Attempt a serve and record the swing itself. The software renderer may
  # process an input several frames after xdotool sends it, so start the clip
  # first and inspect the whole response rather than one early still.
  xdotool mousemove --window "$window" 640 280
  ffmpeg -y -loglevel warning -f x11grab -framerate 12 -video_size 1280x720 \
    -i "$DISPLAY" -t 4 -vf scale=960:-2 -c:v libx264 -preset ultrafast \
    -pix_fmt yuv420p "$capture_dir/racket-swing.mp4" > "$capture_dir/racket-swing-ffmpeg.log" 2>&1 &
  swing_clip_pid=$!
  sleep .3
  xdotool key f
  sleep 1
  import -window "$window" "$capture_dir/racket-swing.png"
  # Exercise keyboard-only clears and follow incoming Elite shots through the
  # gold smash warning, capturing each available contact cue.
  # Follow the live movement cue with keyboard input until the contact window opens.
  # This is a scripted input check; it does not measure Windows input feel.
  contact_window_found=0
  contact_cue_frame_saved=0
  contact_shot_registered=0
  smash_warning_found=0
  smash_contact_found=0
  hold_prompt_capture_saved=0
  shot_buffer_capture_saved=0
  buffer_attempt_count=0
  last_buffer_attempt=0
  incoming_flight_active=0
  shot_buffer_active=0
  banner_check_due=0
  active_move_key=""
  dash_used=0
  printf "Contact scan input actions:\n" > "$capture_dir/contact-window-inputs.txt"
  ffmpeg -y -loglevel warning -f x11grab -framerate 12 -video_size 1280x720 \
    -i "$DISPLAY" -t 5 -vf scale=960:-2 -c:v libx264 -preset ultrafast \
    -pix_fmt yuv420p "$capture_dir/contact-window-approach.mp4" > "$capture_dir/contact-window-ffmpeg.log" 2>&1 &
  contact_clip_pid=$!
  for attempt in $(seq 1 40); do
    frame="$capture_dir/contact-window-search.png"
    hud_image="$capture_dir/contact-window-guidance-crop.png"
    message_image="$capture_dir/contact-window-message-hud.png"
    import -window "$window" "$frame"
    if (( attempt <= 8 )); then
      cp "$frame" "$capture_dir/contact-window-check-$(printf '%02d' "$attempt").png"
    fi
    convert "$frame" -crop 280x32+20+42 +repage -resize 200% -colorspace Gray "$hud_image"
    hud_text="$(tesseract "$hud_image" stdout --psm 7 2>/dev/null | tr '[:upper:]' '[:lower:]')"
    frame_text="$(printf "%s" "$hud_text" | tr "\n" " ")"
    printf "Frame %02d: %s\n" "$attempt" "$frame_text" >> "$capture_dir/contact-window-guidance.txt"

    if grep -qE "hold.*tap[[:space:]]*shot" <<< "$hud_text" \
      && (( hold_prompt_capture_saved == 0 )); then
      cp "$frame" "$capture_dir/hold-position-shot-prompt.png"
      printf "The hold-position shot prompt appeared after %s cue checks: %s\n" \
        "$attempt" "$frame_text" > "$capture_dir/hold-position-shot-prompt-result.txt"
      hold_prompt_capture_saved=1
    fi

    if grep -qE "to rivals|receive next|serve next" <<< "$hud_text"; then
      incoming_flight_active=0
      shot_buffer_active=0
      last_buffer_attempt=0
    fi
    if grep -q "return" <<< "$hud_text" && ! grep -qE "clear[[:space:]-]*ready" <<< "$hud_text"; then
      shot_buffer_active=0
    fi
    if grep -qE "return|smash[[:space:]-]*in|hit[[:space:]]*now|hold.*(watch|tap|buffer)|(go|move)[[:space:]]*(left|right|in|back)" <<< "$hud_text"; then
      if (( incoming_flight_active == 0 )); then
        incoming_flight_active=1
        shot_buffer_active=0
        last_buffer_attempt=0
      fi
    fi
    if (( incoming_flight_active == 1 && shot_buffer_active == 0 )) \
      && (( last_buffer_attempt == 0 || attempt - last_buffer_attempt >= 2 )); then
      # A shot can buffer before the player reaches the ring, including when
      # the guidance says to hold position and watch rather than move.
      buffer_attempt_count=$((buffer_attempt_count + 1))
      xdotool keydown --clearmodifiers q
      sleep .12
      xdotool keyup q
      last_buffer_attempt=$attempt
      banner_check_due=$((attempt + 1))
      printf "Frame %02d: tapped Q to buffer a clear during the incoming flight.\n" "$attempt" >> "$capture_dir/contact-window-inputs.txt"
    fi
    if grep -qE "clear[[:space:]-]*ready" <<< "$hud_text" && (( shot_buffer_capture_saved == 0 )); then
      cp "$frame" "$capture_dir/shot-buffer-meter.png"
      printf "The HUD confirmed the Q buffer: %s\n" "$frame_text" > "$capture_dir/shot-buffer-meter-result.txt"
      shot_buffer_capture_saved=1
    fi
    if grep -qE "clear[[:space:]-]*ready" <<< "$hud_text"; then shot_buffer_active=1; fi
    if is_smash_warning_cue "$hud_text"; then
      if (( smash_warning_found == 0 )); then
        cp "$frame" "$capture_dir/incoming-smash-warning.png"
        printf "The incoming smash warning appeared after %s cue checks: %s\n" \
          "$attempt" "$frame_text" > "$capture_dir/incoming-smash-warning-result.txt"
      fi
      smash_warning_found=1
    fi
    if grep -q "smash" <<< "$hud_text" && grep -qE "hit[[:space:]]*now|hit[[:space:]]*window" <<< "$hud_text"; then
      if (( smash_contact_found == 0 )); then
        cp "$frame" "$capture_dir/incoming-smash-hit-window.png"
        printf "The incoming smash reached the contact cue after %s checks: %s\n" \
          "$attempt" "$frame_text" > "$capture_dir/incoming-smash-hit-window-result.txt"
      fi
      smash_contact_found=1
    fi
    if (( banner_check_due > 0 && attempt >= banner_check_due )); then
      convert "$frame" -crop 1000x85+140+632 +repage -resize 200% -colorspace Gray "$message_image"
      message_text="$(tesseract "$message_image" stdout --psm 7 2>/dev/null | tr '[:upper:]' '[:lower:]')"
      banner_check_due=0
      if grep -qE "aqua[[:space:]-]*clear" <<< "$message_text" \
        && ! grep -qE "rival" <<< "$message_text"; then
        cp "$frame" "$capture_dir/contact-window-shot.png"
        printf "The rally banner confirmed a player clear during the guided approach: %s\n" \
          "$(printf "%s" "$message_text" | tr "\n" " ")" > "$capture_dir/contact-window-shot-result.txt"
        contact_shot_registered=1
        if (( contact_window_found == 0 )); then
          printf "A player clear banner confirmed contact during the guided approach; no separate HIT NOW frame was captured.\n" \
            > "$capture_dir/contact-window-result.txt"
        fi
        contact_window_found=1
        if [[ -n "$active_move_key" ]]; then
          xdotool keyup "$active_move_key"
          active_move_key=""
        fi
      fi
    fi
    if grep -qE "hit[[:space:]]*now|hit[[:space:]]*window" <<< "$hud_text"; then
      if (( contact_cue_frame_saved == 0 )); then
        cp "$frame" "$capture_dir/contact-window.png"
        printf "The contact window appeared after %s cue checks: %s\n" \
          "$attempt" "$frame_text" > "$capture_dir/contact-window-result.txt"
        contact_cue_frame_saved=1
      fi
      contact_window_found=1
      if (( smash_contact_found == 1 )); then
        cp "$frame" "$capture_dir/incoming-smash-hit-window.png"
        printf "The incoming smash contact cue appeared after %s checks: %s\n" \
          "$attempt" "$frame_text" > "$capture_dir/incoming-smash-hit-window-result.txt"
      fi
      if [[ -n "$active_move_key" ]]; then
        xdotool keyup "$active_move_key"
        active_move_key=""
      fi
      # The rally event banner can change quickly after contact, so sample it
      # for several frames after sending the shot.
      xdotool keydown --clearmodifiers q
      sleep .16
      xdotool keyup q
      for reply_attempt in $(seq 1 6); do
        sleep .12
        reply="$capture_dir/contact-window-shot.png"
        reply_message="$capture_dir/contact-window-shot-message.png"
        import -window "$window" "$reply"
        convert "$reply" -crop 1000x85+140+632 +repage -resize 200% -colorspace Gray "$reply_message"
        reply_message_text="$(tesseract "$reply_message" stdout --psm 6 2>/dev/null | tr '[:upper:]' '[:lower:]')"
        if grep -qE "aqua[[:space:]-]*clear" <<< "$reply_message_text" \
          && ! grep -qE "rival" <<< "$reply_message_text"; then
          printf "The scripted Q reached the rally event banner: %s\n" \
            "$(printf "%s" "$reply_message_text" | tr "\n" " ")" > "$capture_dir/contact-window-shot-result.txt"
          contact_shot_registered=1
          break
        fi
      done
      if (( contact_shot_registered == 0 )); then
        printf "Q was pressed at contact, but the event banner showed no clear-hit confirmation: %s\n" \
          "$(printf "%s" "$reply_message_text" | tr "\n" " ")" > "$capture_dir/contact-window-shot-result.txt"
      fi
      if (( smash_contact_found == 1 )); then break; fi
    fi

    move_key=""
    if grep -qE "(go|move)[[:space:]]*left" <<< "$hud_text"; then move_key=a
    elif grep -qE "(go|move)[[:space:]]*right" <<< "$hud_text"; then move_key=d
    elif grep -qE "(go|move)[[:space:]]*in" <<< "$hud_text"; then move_key=w
    elif grep -qE "(go|move)[[:space:]]*back" <<< "$hud_text"; then move_key=s
    fi

    if [[ -n "$move_key" ]]; then
      if [[ "$active_move_key" != "$move_key" ]]; then
        if [[ -n "$active_move_key" ]]; then xdotool keyup "$active_move_key"; fi
        xdotool keydown --clearmodifiers "$move_key"
        active_move_key=$move_key
      fi
      if (( smash_warning_found == 1 && dash_used == 0 )); then
        # Save the ready dash for an incoming smash and follow its live direction.
        xdotool keydown Shift_L
        sleep .18
        xdotool keyup Shift_L
        dash_used=1
        printf "Frame %02d: dashed toward the incoming smash cue.\n" "$attempt" >> "$capture_dir/contact-window-inputs.txt"
      fi
      printf "Frame %02d: holding %s toward the latest HUD cue.\n" "$attempt" "$move_key" >> "$capture_dir/contact-window-inputs.txt"
      # Keep direction held through the next cue check instead of waiting idle.
      sleep .08
    else
      if [[ -n "$active_move_key" ]]; then
        xdotool keyup "$active_move_key"
        active_move_key=""
      fi
      sleep .08
    fi
  done
  if [[ -n "$active_move_key" ]]; then xdotool keyup "$active_move_key"; fi
  wait "$contact_clip_pid"
  if (( contact_shot_registered == 1 && contact_window_found == 0 )); then
    printf "A player clear banner confirmed contact during the guided approach; no separate HIT NOW frame was captured.\n" \
      > "$capture_dir/contact-window-result.txt"
  elif (( contact_window_found == 0 )); then
    import -window "$window" "$capture_dir/contact-window-not-reached.png"
    printf "The scripted movement did not enter the contact window.\n" > "$capture_dir/contact-window-result.txt"
    if (( contact_shot_registered == 0 )); then
      printf "No clear-hit banner was observed during the guided approach.\n" > "$capture_dir/contact-window-shot-result.txt"
    fi
  fi
  if (( shot_buffer_capture_saved == 0 )); then
    printf "Q was tapped %s times, but the capture never observed a CLEAR READY cue.\n" \
      "$buffer_attempt_count" > "$capture_dir/shot-buffer-meter-result.txt"
  fi
  if (( smash_warning_found == 0 )); then
    printf "No incoming smash warning was observed in %s guidance checks.\n" "$attempt" \
      > "$capture_dir/incoming-smash-warning-result.txt"
  fi
  if (( smash_contact_found == 0 )); then
    printf "No incoming smash contact cue was observed in the guided approach.\n" \
      > "$capture_dir/incoming-smash-hit-window-result.txt"
  fi
  if (( hold_prompt_capture_saved == 0 )); then
    printf "No hold-position shot prompt was observed in %s guidance checks.\n" "$attempt" \
      > "$capture_dir/hold-position-shot-prompt-result.txt"
  fi

  shot_key_index=0
  for key in q e r q e r; do
    shot_key_index=$((shot_key_index + 1))
    xdotool key "$key"
    sleep .1
    import -window "$window" "$capture_dir/shot-buffered-$shot_key_index.png"
    if (( shot_key_index == 1 )); then
      sleep 2
      import -window "$window" "$capture_dir/return-guidance-after-buffer.png"
    elif (( shot_key_index == 5 )); then
      sleep 1
      import -window "$window" "$capture_dir/shot-buffer-expired.png"
    else
      sleep .28
    fi
  done
  wait "$swing_clip_pid"
  ffmpeg -y -loglevel error -i "$capture_dir/racket-swing.mp4" \
    -vf fps=4,scale=480:-2,tile=4x4 -frames:v 1 "$capture_dir/racket-swing-sheet.png"
  sleep 1
  import -window "$window" "$capture_dir/rally-early.png"
  sleep 3
  import -window "$window" "$capture_dir/rally-middle.png"
  sleep 4
  import -window "$window" "$capture_dir/rally-late.png"
  if [[ "${CAPTURE_EXTENDED_RALLY:-0}" == 1 ]]; then
    # Record the extended rally continuously so short warning cues can be inspected
    # between the slower OCR-guided samples.
    ffmpeg -y -loglevel warning -f x11grab -framerate 12 -video_size 1280x720 \
      -i "$DISPLAY" -t 120 -vf scale=960:-2 -c:v libx264 -preset ultrafast -crf 29 \
      -pix_fmt yuv420p "$capture_dir/extended-rally-live.mp4" \
      > "$capture_dir/extended-rally-live-ffmpeg.log" 2>&1 &
    extended_video_pid=$!
    extended_attempt=0
    extended_dash_used="$dash_used"
    extended_last_buffer_attempt=0
    extended_last_serve_attempt=0
    extended_restart_count=0
    extended_move_key=""
    printf "Extended rally HUD cue scan:\n" > "$capture_dir/extended-rally-cues.txt"
    : > "$capture_dir/extended-rally-match-results.txt"
    for extended_attempt in $(seq 1 180); do
      extended_frame="$capture_dir/extended-rally-monitor-frame.png"
      extended_hud_image="$capture_dir/extended-rally-guidance-crop.png"
      import -window "$window" "$extended_frame"
      convert "$extended_frame" -crop 280x32+20+42 +repage -resize 200% -colorspace Gray "$extended_hud_image"
      extended_hud_text="$(tesseract "$extended_hud_image" stdout --psm 7 2>/dev/null | tr '[:upper:]' '[:lower:]')"
      extended_frame_text="$(printf "%s" "$extended_hud_text" | tr "\n" " ")"
      printf "Sample %03d: %s\n" "$extended_attempt" "$extended_frame_text" >> "$capture_dir/extended-rally-cues.txt"

      if is_smash_warning_cue "$extended_hud_text"; then
        if (( smash_warning_found == 0 )); then
          cp "$extended_frame" "$capture_dir/incoming-smash-warning.png"
          printf "The incoming smash warning appeared during the extended rally at sample %s: %s\n" \
            "$extended_attempt" "$extended_frame_text" > "$capture_dir/incoming-smash-warning-result.txt"
        fi
        smash_warning_found=1
      fi
      if grep -q "smash" <<< "$extended_hud_text" \
        && grep -qE "hit[[:space:]-]*now|hit[[:space:]-]*window" <<< "$extended_hud_text"; then
        if (( smash_contact_found == 0 )); then
          cp "$extended_frame" "$capture_dir/incoming-smash-hit-window.png"
          printf "The incoming smash contact cue appeared during the extended rally at sample %s: %s\n" \
            "$extended_attempt" "$extended_frame_text" > "$capture_dir/incoming-smash-hit-window-result.txt"
        fi
        smash_contact_found=1
      fi

      if (( extended_attempt % 4 == 0 )); then
        extended_match_end_image="$capture_dir/extended-rally-match-end-crop.png"
        convert "$extended_frame" -crop 520x150+380+200 +repage -resize 200% -colorspace Gray \
          "$extended_match_end_image"
        extended_match_end_text="$(tesseract "$extended_match_end_image" stdout --psm 6 2>/dev/null | tr '[:upper:]' '[:lower:]')"
        if grep -qE "match[[:space:]]+(lost|won)" <<< "$extended_match_end_text"; then
          extended_restart_count=$((extended_restart_count + 1))
          cp "$extended_frame" "$capture_dir/match-end-1280x720.png"
          printf "Sample %03d: %s\n" "$extended_attempt" \
            "$(printf "%s" "$extended_match_end_text" | tr "\n" " ")" \
            >> "$capture_dir/extended-rally-match-results.txt"
          if (( extended_restart_count > 1 )); then
            printf "Stopped after capturing a second completed match.\n" \
              >> "$capture_dir/extended-rally-match-results.txt"
            break
          fi
          resize_game_window 1920 1080
          sleep 2
          import -window root "$capture_dir/match-end-1920x1080.png"
          resize_game_window 1280 720
          sleep 1
          printf "Captured the result screen at 1280×720 and 1920×1080; resumed for additional serves.\n" \
            >> "$capture_dir/extended-rally-match-results.txt"
          if [[ -n "$active_move_key" ]]; then
            xdotool keyup "$active_move_key"
            active_move_key=""
          fi
          xdotool key Return
          sleep 2
          extended_last_buffer_attempt=0
          extended_last_serve_attempt=0
          extended_dash_used=0
          dash_used=0
          continue
        fi
      fi

      extended_move_key=""
      if grep -qE "(go|move)[[:space:]]*left" <<< "$extended_hud_text"; then extended_move_key=a
      elif grep -qE "(go|move)[[:space:]]*right" <<< "$extended_hud_text"; then extended_move_key=d
      elif grep -qE "(go|move)[[:space:]]*in" <<< "$extended_hud_text"; then extended_move_key=w
      elif grep -qE "(go|move)[[:space:]]*back" <<< "$extended_hud_text"; then extended_move_key=s
      fi
      if [[ -n "$extended_move_key" ]]; then
        if [[ "$active_move_key" != "$extended_move_key" ]]; then
          if [[ -n "$active_move_key" ]]; then xdotool keyup "$active_move_key"; fi
          xdotool keydown --clearmodifiers "$extended_move_key"
          active_move_key="$extended_move_key"
        fi
        if (( smash_warning_found == 1 && extended_dash_used == 0 )); then
          xdotool keydown Shift_L
          sleep .18
          xdotool keyup Shift_L
          extended_dash_used=1
          dash_used=1
          printf "Sample %03d: dashed toward the incoming smash cue.\n" \
            "$extended_attempt" >> "$capture_dir/contact-window-inputs.txt"
        fi
      elif [[ -n "$active_move_key" ]]; then
        xdotool keyup "$active_move_key"
        active_move_key=""
      fi
      if { grep -qE "return|hit[[:space:]]*now|hold.*(watch|tap|buffer)" <<< "$extended_hud_text" \
           || is_smash_warning_cue "$extended_hud_text"; } \
        && (( extended_last_buffer_attempt == 0 || extended_attempt - extended_last_buffer_attempt >= 2 )); then
        xdotool keydown --clearmodifiers q
        sleep .08
        xdotool keyup q
        extended_last_buffer_attempt=$extended_attempt
        printf "Sample %03d: buffered Q while tracking the incoming cue.\n" \
          "$extended_attempt" >> "$capture_dir/contact-window-inputs.txt"
      fi
      if grep -qE "your[[:space:]]+serve|serve.*tap[[:space:]]*shot" <<< "$extended_hud_text" \
        && (( extended_last_serve_attempt == 0 || extended_attempt - extended_last_serve_attempt >= 2 )); then
        xdotool keydown --clearmodifiers q
        sleep .08
        xdotool keyup q
        extended_last_serve_attempt=$extended_attempt
        printf "Sample %03d: tapped Q to start the next serve.\n" \
          "$extended_attempt" >> "$capture_dir/contact-window-inputs.txt"
      fi
      sleep .35
    done
    if [[ -n "$active_move_key" ]]; then
      xdotool keyup "$active_move_key"
      active_move_key=""
    fi
    if kill -0 "$extended_video_pid" 2>/dev/null; then
      kill -INT "$extended_video_pid" 2>/dev/null || true
    fi
    wait "$extended_video_pid" || true
    if (( smash_warning_found == 0 )); then
      printf "No incoming smash warning was observed in %s guided checks or %s extended-rally samples.\n" \
        "$attempt" "$extended_attempt" > "$capture_dir/incoming-smash-warning-result.txt"
    fi
    if (( smash_contact_found == 0 )); then
      printf "No incoming smash contact cue was observed in %s guided checks or %s extended-rally samples.\n" \
        "$attempt" "$extended_attempt" > "$capture_dir/incoming-smash-hit-window-result.txt"
    fi
    if [[ ! -s "$capture_dir/extended-rally-match-results.txt" ]]; then
      printf "The extended-rally scan ended before a scripted match result was recorded.\n" \
        > "$capture_dir/extended-rally-match-results.txt"
    fi
    import -window "$window" "$capture_dir/rally-extended.png"
  fi

  # Optionally record the sequence as well as stills. Software rendering does
  # not represent Windows frame pacing, but the clip helps inspect poses.
  clip_pid=""
  if [[ "${CAPTURE_MOTION_CLIP:-0}" == 1 ]]; then
    ffmpeg -y -loglevel warning -f x11grab -framerate 12 -video_size 1280x720 \
      -i "$DISPLAY" -t 10 -vf scale=960:-2 -c:v libx264 -preset ultrafast \
      -pix_fmt yuv420p "$capture_dir/movement.mp4" > "$capture_dir/ffmpeg.log" 2>&1 &
    clip_pid=$!
    sleep 1
  fi

  # Capture frames after movement inputs; timing on software rendering varies.
  xdotool keydown d
  sleep 1
  import -window "$window" "$capture_dir/after-move-input.png"
  xdotool keyup d
  xdotool keydown space
  sleep .55
  import -window "$window" "$capture_dir/after-jump-input.png"
  xdotool keyup space
  sleep 1
  xdotool keydown d
  xdotool keydown Shift_L
  sleep .55
  import -window "$window" "$capture_dir/after-dash-input.png"
  xdotool keyup Shift_L
  xdotool keyup d
  sleep 1
  if [[ -n "$clip_pid" ]]; then wait "$clip_pid"; fi

  # Return to the title, select the overview camera and capture that composition.
  # Spacing key presses gives the software-rendered player time to handle each one.
  resize_game_window 1920 1080
  sleep 2
  for key in Escape m Down Right Return Down Down Return Escape Return; do
    xdotool key --clearmodifiers "$key"
    sleep 1
  done
  sleep 6
  import -window "$window" "$capture_dir/overview.png"
'
