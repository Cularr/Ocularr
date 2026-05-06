#!/bin/bash
# Configuration parsing for Picker

CONFIG_FILE=".github/cherry-picker-config.yml"

# Parse and validate config file
parse_config() {
    if [ ! -f "$CONFIG_FILE" ]; then
        log_error "Config file $CONFIG_FILE not found"
        exit 1
    fi
    
    log_info "Parsing config from $CONFIG_FILE"
    
    # Read conflictLabel from config (required)
    CONFLICT_LABEL=$(grep '^conflictLabel:' "$CONFIG_FILE" | sed 's/conflictLabel:[[:space:]]*//' | tr -d '"\047')
    if [ -z "$CONFLICT_LABEL" ]; then
        log_error "conflictLabel not set in config file"
        exit 1
    fi
    log_debug "Using conflict label: $CONFLICT_LABEL"
    
    # Read commitHistoryDepth from config (required)
    COMMIT_HISTORY_DEPTH=$(grep '^commitHistoryDepth:' "$CONFIG_FILE" | sed 's/commitHistoryDepth:[[:space:]]*//' | tr -d '"\047')
    if [ -z "$COMMIT_HISTORY_DEPTH" ] || [ "$COMMIT_HISTORY_DEPTH" -le 0 ] 2>/dev/null; then
        log_error "commitHistoryDepth not set or invalid in config file"
        exit 1
    fi
    log_debug "Using commit history depth: $COMMIT_HISTORY_DEPTH"
}

# Process all rules from config
process_rules() {
    log_info "Starting picker..."
    
    # Read YAML config and extract rules
    # Simple parsing - assumes specific format
    local in_rules=false
    local current_base=""
    local current_upstream=""
    local rules_processed=0
    local rules_failed=0
    
    while IFS= read -r line; do
        # Skip comments and empty lines
        [[ "$line" =~ ^[[:space:]]*# ]] && continue
        [[ -z "${line// }" ]] && continue
        
        # Check if we're in rules section
        if [[ "$line" =~ ^rules: ]]; then
            in_rules=true
            continue
        fi
        
        # Exit rules section if we hit a non-indented line
        if $in_rules && [[ "$line" =~ ^[^[:space:]] && ! "$line" =~ ^[[:space:]]*- ]]; then
            in_rules=false
        fi
        
        if $in_rules; then
            # New rule entry
            if [[ "$line" =~ ^[[:space:]]*-[[:space:]]*base: ]]; then
                # Process previous rule if exists
                if [ -n "$current_base" ] && [ -n "$current_upstream" ]; then
                    if cherry_pick_commits "$current_base" "$current_upstream"; then
                        rules_processed=$((rules_processed + 1))
                    else
                        rules_failed=$((rules_failed + 1))
                        log_warn "Rule failed: $current_upstream → $current_base"
                    fi
                fi
                
                # Start new rule
                current_base=$(echo "$line" | sed 's/.*base:[[:space:]]*//;s/[[:space:]]*$//')
                current_upstream=""
            elif [[ "$line" =~ ^[[:space:]]+base: ]]; then
                current_base=$(echo "$line" | sed 's/.*base:[[:space:]]*//;s/[[:space:]]*$//')
            elif [[ "$line" =~ ^[[:space:]]+upstream: ]]; then
                current_upstream=$(echo "$line" | sed 's/.*upstream:[[:space:]]*//;s/[[:space:]]*$//')
            fi
        fi
    done < "$CONFIG_FILE"
    
    # Process last rule
    if [ -n "$current_base" ] && [ -n "$current_upstream" ]; then
        if cherry_pick_commits "$current_base" "$current_upstream"; then
            rules_processed=$((rules_processed + 1))
        else
            rules_failed=$((rules_failed + 1))
            log_warn "Rule failed: $current_upstream → $current_base"
        fi
    fi
    
    log_separator
    log_info "Picker completed"
    log_info "Rules processed: $rules_processed"
    if [ $rules_failed -gt 0 ]; then
        log_warn "Rules failed: $rules_failed"
    fi
}
