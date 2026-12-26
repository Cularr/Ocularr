import translate from 'Utilities/String/translate';
import { SortableHandleOption } from './SortableHandle';

export default function getMoveOptions(
  item: string,
  isFirst: boolean,
  isLast: boolean,
  onMove: (offset: number) => void
): SortableHandleOption[] {
  return [
    {
      isDisabled: isFirst,
      label: translate('MoveItemUp', { item }),
      onPress: () => onMove(-1),
    },
    {
      isDisabled: isLast,
      label: translate('MoveItemDown', { item }),
      onPress: () => onMove(1),
    },
  ];
}
