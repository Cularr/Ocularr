import { useSortable } from '@dnd-kit/react/sortable';
import classNames from 'classnames';
import React, { useCallback, useState } from 'react';
import Card from 'Components/Card';
import Label from 'Components/Label';
import IconButton from 'Components/Link/IconButton';
import ConfirmModal from 'Components/Modal/ConfirmModal';
import SortableHandle, {
  SortableHandleOption,
} from 'Components/Sortable/SortableHandle';
import TagList from 'Components/TagList';
import { icons, kinds, sizes } from 'Helpers/Props';
import { Tag } from 'Tags/useTags';
import translate from 'Utilities/String/translate';
import DelayProfileItem from './DelayProfileItem';
import EditDelayProfileModal from './EditDelayProfileModal';
import {
  DelayProfileItem as DelayProfileItemType,
  useDeleteDelayProfile,
} from './useDelayProfiles';
import styles from './DelayProfile.module.css';

interface DelayProfileProps {
  id: number;
  index: number;
  items: DelayProfileItemType[];
  tags: number[];
  tagList: ReadonlyArray<Tag>;
  isFirst: boolean;
  isLast: boolean;
  onMove: (id: number, offset: number) => void;
}

function DelayProfile({
  id,
  index,
  items,
  tags,
  tagList,
  isFirst,
  isLast,
  onMove,
}: DelayProfileProps) {
  const { deleteDelayProfile } = useDeleteDelayProfile(id);

  const { ref, handleRef, isDragging } = useSortable({
    id,
    index,
    disabled: id === 1,
  });

  const [isEditDelayProfileModalOpen, setIsEditDelayProfileModalOpen] =
    useState(false);

  const [isDeleteDelayProfileModalOpen, setIsDeleteDelayProfileModalOpen] =
    useState(false);

  const itemLabel = translate('DelayProfileNumber', { number: index + 1 });
  const moveOptions: SortableHandleOption[] = [
    {
      isDisabled: isFirst,
      label: translate('MoveItemUp', { item: itemLabel }),
      onPress: () => onMove(id, -1),
    },
    {
      isDisabled: isLast,
      label: translate('MoveItemDown', { item: itemLabel }),
      onPress: () => onMove(id, 1),
    },
  ];

  const handleEditDelayProfilePress = useCallback(() => {
    setIsEditDelayProfileModalOpen(true);
  }, []);

  const handleEditDelayProfileModalClose = useCallback(() => {
    setIsEditDelayProfileModalOpen(false);
  }, []);

  const handleDeleteDelayProfilePress = useCallback(() => {
    setIsEditDelayProfileModalOpen(false);
    setIsDeleteDelayProfileModalOpen(true);
  }, []);

  const handleDeleteDelayProfileModalClose = useCallback(() => {
    setIsDeleteDelayProfileModalOpen(false);
  }, []);

  const handleConfirmDeleteDelayProfile = useCallback(() => {
    deleteDelayProfile();
  }, [deleteDelayProfile]);

  return (
    <div ref={ref}>
      <Card
        className={classNames(
          styles.delayProfile,
          id === 1 && styles.isDefault,
          isDragging && styles.isDragging
        )}
        overlayClassName={styles.overlay}
        overlayContent={true}
        aria-label={translate('EditDelayProfile')}
        onPress={handleEditDelayProfilePress}
      >
        <div className={styles.colDrag}>
          {id === 1 ? null : (
            <SortableHandle
              className={styles.dragHandle}
              handleRef={handleRef}
              label={itemLabel}
              options={moveOptions}
            />
          )}
        </div>

        <div className={styles.colScope}>
          {id === 1 ? (
            <Label dot={false} kind={kinds.DEFAULT} size={sizes.MEDIUM}>
              {translate('Default')}
            </Label>
          ) : null}

          {tags.length ? (
            <TagList tags={tags} tagList={tagList} />
          ) : (
            <span className={styles.anyText}>{translate('Any')}</span>
          )}
        </div>

        <div className={styles.colItems}>
          {items.map((item) => (
            <DelayProfileItem key={item.protocol} {...item} />
          ))}
        </div>

        <div className={styles.colActions}>
          {id === 1 ? null : (
            <IconButton
              className={styles.actionButton}
              title={translate('DeleteDelayProfile')}
              aria-label={translate('DeleteDelayProfile')}
              name={icons.DELETE}
              onPress={handleDeleteDelayProfilePress}
            />
          )}
        </div>
      </Card>

      <EditDelayProfileModal
        id={id}
        isOpen={isEditDelayProfileModalOpen}
        onModalClose={handleEditDelayProfileModalClose}
        onDeleteDelayProfilePress={handleDeleteDelayProfilePress}
      />

      <ConfirmModal
        isOpen={isDeleteDelayProfileModalOpen}
        kind={kinds.DANGER}
        title={translate('DeleteDelayProfile')}
        message={translate('DeleteDelayProfileMessageText')}
        confirmLabel={translate('Delete')}
        onConfirm={handleConfirmDeleteDelayProfile}
        onCancel={handleDeleteDelayProfileModalClose}
      />
    </div>
  );
}

export default DelayProfile;
