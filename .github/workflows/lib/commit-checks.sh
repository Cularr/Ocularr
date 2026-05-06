#!/bin/bash
# Commit checking functions for Picker

# Check if commit was already cherry-picked (searches last N commits)
check_if_already_picked() {
    local commit_sha=$1
    local base_branch=$2
    
    if [ -z "$commit_sha" ] || [ -z "$base_branch" ]; then
        log_error "Missing required parameters for check_if_already_picked"
        return 1
    fi
    
    log_debug "Checking if $commit_sha already picked in $base_branch" >&2
    
    # Search last N commits for the original SHA in commit messages
    if git log "-${COMMIT_HISTORY_DEPTH}" --all-match --grep="cherry picked from commit $commit_sha" "$base_branch" --format=%H 2>/dev/null | head -1 | grep -q .; then
        log_debug "Found commit $commit_sha in branch history" >&2
        return 0  # Found - already picked
    else
        log_debug "Commit $commit_sha not found in branch history" >&2
        return 1  # Not found - needs picking
    fi
}

# Check if issue exists for this commit (open or closed)
check_if_issue_exists() {
    local commit_sha=$1
    
    log_debug "Checking for issues related to commit $commit_sha" >&2
    
    # Check if label exists first (using simpler grep approach)
    local label_exists=false
    if gh label list --limit 1000 2>/dev/null | grep -qF "$CONFLICT_LABEL"; then
        label_exists=true
        log_debug "Label '$CONFLICT_LABEL' exists" >&2
    else
        log_debug "Label '$CONFLICT_LABEL' not found" >&2
    fi
    
    # Check for open issues
    local open_issue
    if [ "$label_exists" = true ]; then
        open_issue=$(gh issue list \
            --label "$CONFLICT_LABEL" \
            --state open \
            --search "$commit_sha in:body" \
            --json number \
            --jq ".[0].number" 2>/dev/null)
    else
        # Search without label if it doesn't exist
        open_issue=$(gh issue list \
            --state open \
            --search "$commit_sha in:body" \
            --json number \
            --jq ".[0].number" 2>/dev/null)
    fi
    
    if [ -n "$open_issue" ] && [ "$open_issue" != "null" ]; then
        log_debug "Found open issue #$open_issue for commit $commit_sha" >&2
        echo "open:$open_issue"
        return 0
    fi
    
    # Check for closed issues
    local closed_issue
    if [ "$label_exists" = true ]; then
        closed_issue=$(gh issue list \
            --label "$CONFLICT_LABEL" \
            --state closed \
            --search "$commit_sha in:body" \
            --json number \
            --jq ".[0].number" 2>/dev/null)
    else
        # Search without label if it doesn't exist
        closed_issue=$(gh issue list \
            --state closed \
            --search "$commit_sha in:body" \
            --json number \
            --jq ".[0].number" 2>/dev/null)
    fi
    
    if [ -n "$closed_issue" ] && [ "$closed_issue" != "null" ]; then
        log_debug "Found closed issue #$closed_issue for commit $commit_sha" >&2
        echo "closed:$closed_issue"
        return 0
    fi
    
    log_debug "No issues found for commit $commit_sha" >&2
    return 1  # No issue found
}
