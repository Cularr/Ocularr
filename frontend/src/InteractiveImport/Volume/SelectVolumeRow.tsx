import React, { useCallback } from 'react';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import styles from './SelectVolumeRow.module.css';

interface SelectVolumeRowProps {
  volumeNumber: number;
  isSelected?: boolean;
  onVolumeSelect(volume: number): unknown;
}

function SelectVolumeRow(props: SelectVolumeRowProps) {
  const { volumeNumber, isSelected, onVolumeSelect } = props;

  const onVolumeSelectWrapper = useCallback(() => {
    onVolumeSelect(volumeNumber);
  }, [volumeNumber, onVolumeSelect]);

  return (
    <Link
      className={styles.volume}
      component="div"
      onPress={onVolumeSelectWrapper}
    >
      {isSelected === undefined ? null : (
        <Icon
          className={styles.selectIcon}
          name={isSelected ? icons.CHECK_SQUARE : icons.SQUARE}
        />
      )}
      {volumeNumber === 0
        ? translate('Specials')
        : translate('SeasonNumberToken', { volumeNumber })}
    </Link>
  );
}

export default SelectVolumeRow;
