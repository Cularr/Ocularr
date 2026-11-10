import classNames from 'classnames';
import React, { useCallback } from 'react';
import IconButton from 'Components/Link/IconButton';
import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import { CONTENT_RATING_LEVELS, ContentRatingLevel } from './contentRatings';
import styles from './ContentRatingPicker.module.css';

const LEVELS = {
  safe: { icon: icons.CONTENT_SAFE, label: 'Safe' },
  suggestive: { icon: icons.CONTENT_SUGGESTIVE, label: 'Suggestive' },
  erotica: { icon: icons.CONTENT_EROTICA, label: 'Erotica' },
  pornographic: { icon: icons.CONTENT_PORNOGRAPHIC, label: 'Pornographic' },
};

interface ContentRatingButtonProps {
  level: ContentRatingLevel;
  isIncluded: boolean;
  isSelected: boolean;
  onPress: (value: ContentRatingLevel) => void;
}

function ContentRatingButton({
  level,
  isIncluded,
  isSelected,
  onPress,
}: ContentRatingButtonProps) {
  const label = translate('ContentRatingUpTo', {
    rating: translate(LEVELS[level].label),
  });

  const handlePress = useCallback(() => {
    onPress(level);
  }, [level, onPress]);

  return (
    <IconButton
      className={classNames(
        styles.level,
        isIncluded && styles.included,
        isSelected && styles.selected
      )}
      name={LEVELS[level].icon}
      size={16}
      title={label}
      aria-label={label}
      aria-pressed={isSelected}
      onPress={handlePress}
    />
  );
}

interface ContentRatingPickerProps {
  value: ContentRatingLevel;
  onChange: (value: ContentRatingLevel) => void;
}

function ContentRatingPicker({ value, onChange }: ContentRatingPickerProps) {
  const selectedIndex = CONTENT_RATING_LEVELS.indexOf(value);

  return (
    <div
      className={styles.picker}
      role="group"
      aria-label={translate('ContentRating')}
    >
      {CONTENT_RATING_LEVELS.map((level, index) => (
        <ContentRatingButton
          key={level}
          level={level}
          isIncluded={index <= selectedIndex}
          isSelected={index === selectedIndex}
          onPress={onChange}
        />
      ))}
    </div>
  );
}

export default ContentRatingPicker;
