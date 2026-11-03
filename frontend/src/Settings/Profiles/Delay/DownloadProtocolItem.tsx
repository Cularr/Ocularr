import { useSortable } from '@dnd-kit/react/sortable';
import classNames from 'classnames';
import React, { useCallback } from 'react';
import CheckInput from 'Components/Form/CheckInput';
import FormInput from 'Components/Form/FormInput';
import SortableHandle, {
  SortableHandleOption,
} from 'Components/Sortable/SortableHandle';
import { inputTypes } from 'Helpers/Props';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import { DelayProfileItem } from './useDelayProfiles';
import styles from './DownloadProtocolItem.module.css';

interface DownloadProtocolItemProps extends DelayProfileItem {
  index: number;
  isFirst: boolean;
  isLast: boolean;
  onItemChange: (index: number, change: Partial<DelayProfileItem>) => void;
  onMove: (index: number, offset: number) => void;
}

function DownloadProtocolItem({
  index,
  protocol,
  name,
  allowed,
  delay,
  isFirst,
  isLast,
  onItemChange,
  onMove,
}: DownloadProtocolItemProps) {
  const { ref, handleRef, isDragging } = useSortable({ id: protocol, index });

  const handleAllowedChange = useCallback(
    ({ value }: InputChanged<boolean>) => {
      onItemChange(index, { allowed: value });
    },
    [index, onItemChange]
  );

  const handleDelayChange = useCallback(
    ({ value }: InputChanged<number | null>) => {
      onItemChange(index, { delay: value ?? 0 });
    },
    [index, onItemChange]
  );

  const moveOptions: SortableHandleOption[] = [
    {
      isDisabled: isFirst,
      label: translate('MoveItemUp', { item: name }),
      onPress: () => onMove(index, -1),
    },
    {
      isDisabled: isLast,
      label: translate('MoveItemDown', { item: name }),
      onPress: () => onMove(index, 1),
    },
  ];

  return (
    <div
      ref={ref}
      className={classNames(
        styles.downloadProtocolItem,
        isDragging && styles.isDragging
      )}
    >
      <label className={styles.nameContainer}>
        <CheckInput
          className={styles.checkInput}
          containerClassName={styles.checkInputContainer}
          name={`${protocol}.allowed`}
          value={allowed}
          onChange={handleAllowedChange}
        />

        <div className={classNames(styles.name, !allowed && styles.notAllowed)}>
          {name}
        </div>
      </label>

      <label className={styles.delayLabel} htmlFor={`${protocol}.delay`}>
        {translate('ProtocolDelay', { protocol: name })}
      </label>

      <FormInput
        containerClassName={styles.delayContainer}
        type={inputTypes.NUMBER}
        id={`${protocol}.delay`}
        name={`${protocol}.delay`}
        value={delay}
        min={0}
        unit="minutes"
        onChange={handleDelayChange}
      />

      <SortableHandle
        className={styles.dragHandle}
        handleRef={handleRef}
        label={name}
        options={moveOptions}
      />
    </div>
  );
}

export default DownloadProtocolItem;
