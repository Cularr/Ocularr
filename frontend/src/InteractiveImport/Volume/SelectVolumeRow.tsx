import React, { useCallback } from 'react';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import { icons } from 'Helpers/Props';
import styles from './SelectVolumeRow.module.css';

interface SelectVolumeRowProps {
  volumeKey: string;
  label: string;
  isSelected: boolean;
  onVolumeSelect(volumeKey: string): unknown;
}

function SelectVolumeRow(props: SelectVolumeRowProps) {
  const { volumeKey, label, isSelected, onVolumeSelect } = props;

  const onVolumeSelectWrapper = useCallback(() => {
    onVolumeSelect(volumeKey);
  }, [volumeKey, onVolumeSelect]);

  return (
    <Link
      className={styles.volume}
      component="div"
      onPress={onVolumeSelectWrapper}
    >
      <Icon
        className={styles.selectIcon}
        name={isSelected ? icons.CHECK_SQUARE : icons.SQUARE}
      />
      {label}
    </Link>
  );
}

export default SelectVolumeRow;
